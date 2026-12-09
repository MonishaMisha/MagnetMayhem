using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

namespace MagnetMayhem.Audio
{
    public enum SfxId { Click, MagnetOn, Clink, Explosion, Glass, Crunch, Bank, Whoosh, Snap, PowerUp, Roar, Stomp, Win, Fail }

    public interface ISfxPlayer
    {
        void Play(SfxId id, float volume = 1f, float pitchJitter = 0.06f);
        void SetHum(bool on);
    }

    // All sounds are synthesised at startup, so the build ships no audio files.
    public static class SfxSynth
    {
        public const int Rate = 22050;
        private static readonly Random Rng = new Random(1234);

        private static float Noise() => (float)(Rng.NextDouble() * 2.0 - 1.0);

        private static AudioClip Make(string name, float seconds, Func<float, float> sample)
        {
            var count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            for (var i = 0; i < count; i++) data[i] = Mathf.Clamp(sample(i / (float)Rate), -1f, 1f);
            var clip = AudioClip.Create(name, count, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static float Sine(float hz, float t) => Mathf.Sin(2f * Mathf.PI * hz * t);
        private static float Square(float hz, float t) => Sine(hz, t) > 0f ? 1f : -1f;
        private static float Saw(float hz, float t) => 2f * (t * hz - Mathf.Floor(t * hz + 0.5f));
        private static float Decay(float t, float rate) => Mathf.Exp(-t * rate);

        public static Dictionary<SfxId, AudioClip> BuildAll()
        {
            var lowpass = 0f;
            var clips = new Dictionary<SfxId, AudioClip>
            {
                [SfxId.Click] = Make("click", 0.06f, t => Square(900f, t) * Decay(t, 60f) * 0.3f),
                [SfxId.MagnetOn] = Make("on", 0.16f, t => Square(200f + t * 2600f, t) * Decay(t, 14f) * 0.18f),
                [SfxId.Clink] = Make("clink", 0.14f, t =>
                    (Sine(1850f, t) * 0.5f + Sine(2790f, t) * 0.3f + Sine(4120f, t) * 0.2f) * Decay(t, 32f) * 0.5f),
                [SfxId.Explosion] = Make("boom", 0.8f, t =>
                {
                    lowpass += (Noise() - lowpass) * Mathf.Lerp(0.5f, 0.05f, t / 0.8f);
                    return (lowpass * 1.6f + Sine(55f - t * 30f, t) * 0.8f) * Decay(t, 5f);
                }),
                [SfxId.Glass] = Make("glass", 0.45f, t =>
                    (Noise() * Decay(t, 30f) * 0.5f + Sine(3200f, t) * Decay(t, 9f) * 0.25f +
                     Sine(4700f, t) * Decay(t, 12f) * 0.2f + Sine(6100f, t + 0.01f) * Decay(t, 7f) * 0.15f) * 0.8f),
                [SfxId.Crunch] = Make("crunch", 0.12f, t =>
                {
                    lowpass += (Noise() - lowpass) * 0.25f;
                    return (lowpass * 1.4f + Square(140f, t) * 0.3f) * Decay(t, 28f) * 0.6f;
                }),
                [SfxId.Bank] = Make("bank", 0.3f, t =>
                    (Square(523f, t) * (t < 0.1f ? 1f : 0f) + Square(784f, t) * (t >= 0.1f ? 1f : 0f)) *
                    Decay(t, 8f) * 0.18f),
                [SfxId.Whoosh] = Make("whoosh", 0.5f, t =>
                {
                    lowpass += (Noise() - lowpass) * 0.12f;
                    return lowpass * Mathf.Sin(Mathf.PI * t / 0.5f) * 1.2f;
                }),
                [SfxId.Snap] = Make("snap", 0.12f, t =>
                    (Sine(620f, t) * 0.6f + Sine(930f, t) * 0.4f + Noise() * Decay(t, 80f) * 0.5f) * Decay(t, 30f) * 0.45f),
                [SfxId.PowerUp] = Make("power", 0.7f, t =>
                    (Square(220f * Mathf.Pow(4f, t / 0.7f), t) * 0.5f + Sine(440f * Mathf.Pow(4f, t / 0.7f), t) * 0.5f) *
                    Mathf.Min(1f, t * 20f) * Decay(t, 2f) * 0.22f),
                [SfxId.Roar] = Make("roar", 1.0f, t =>
                {
                    lowpass += (Noise() - lowpass) * 0.2f;
                    var vibrato = 85f + Mathf.Sin(t * 38f) * 12f - t * 20f;
                    return (Saw(vibrato, t) * 0.5f + lowpass * 0.6f) * Mathf.Min(1f, t * 8f) * Decay(t, 2.5f) * 0.7f;
                }),
                [SfxId.Stomp] = Make("stomp", 1.0f, t =>
                {
                    lowpass += (Noise() - lowpass) * 0.08f;
                    return (Sine(48f - t * 18f, t) * 1.1f + lowpass * 1.5f) * Decay(t, 4f);
                }),
                [SfxId.Win] = Make("win", 0.9f, t =>
                {
                    var step = Mathf.Min(3, Mathf.FloorToInt(t / 0.14f));
                    var hz = new[] { 523f, 659f, 784f, 1047f }[step];
                    var local = t - step * 0.14f;
                    return (Square(hz, t) * 0.35f + Sine(hz * 2f, t) * 0.2f) *
                           Decay(local, step == 3 ? 3f : 10f) * 0.4f;
                }),
                [SfxId.Fail] = Make("fail", 0.7f, t =>
                {
                    var step = Mathf.Min(2, Mathf.FloorToInt(t / 0.18f));
                    var hz = new[] { 392f, 330f, 262f }[step];
                    return Square(hz, t) * Decay(t - step * 0.18f, step == 2 ? 3f : 8f) * 0.2f;
                })
            };
            return clips;
        }

        // whole number of cycles so the loop is seamless
        public static AudioClip BuildHum() => Make("hum", 0.5f, t =>
            (Sine(110f, t) * 0.5f + Square(220f, t) * 0.12f + Sine(330f, t) * 0.15f) * (0.85f + Sine(8f, t) * 0.15f) *
            0.35f);
    }

    public sealed class SfxPlayer : ISfxPlayer
    {
        private readonly Dictionary<SfxId, AudioClip> _clips;
        private readonly AudioSource[] _voices;
        private readonly AudioSource _hum;
        private int _next;

        public SfxPlayer(GameObject host)
        {
            _clips = SfxSynth.BuildAll();
            _voices = new AudioSource[8];
            for (var i = 0; i < _voices.Length; i++)
            {
                _voices[i] = host.AddComponent<AudioSource>();
                _voices[i].playOnAwake = false;
            }

            _hum = host.AddComponent<AudioSource>();
            _hum.clip = SfxSynth.BuildHum();
            _hum.loop = true;
            _hum.playOnAwake = false;
            _hum.volume = 0.5f;
        }

        public void Play(SfxId id, float volume = 1f, float pitchJitter = 0.06f)
        {
            if (!_clips.TryGetValue(id, out var clip)) return;
            var voice = _voices[_next];
            _next = (_next + 1) % _voices.Length;
            voice.pitch = 1f + UnityEngine.Random.Range(-pitchJitter, pitchJitter);
            voice.PlayOneShot(clip, volume);
        }

        public void SetHum(bool on)
        {
            if (on && !_hum.isPlaying) _hum.Play();
            else if (!on && _hum.isPlaying) _hum.Stop();
        }
    }
}
