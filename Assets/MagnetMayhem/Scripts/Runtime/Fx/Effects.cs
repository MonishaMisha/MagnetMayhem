using System.Collections.Generic;
using MagnetMayhem.Core;
using MagnetMayhem.Rendering;
using MagnetMayhem.World;
using UnityEngine;

namespace MagnetMayhem.Fx
{
    public interface IParticleFx
    {
        void Burst(Vector3 position, Color32 color, int count, float speed, float size, float life,
            float gravity = 9f, Vector3 bias = default);
    }

    public interface IFloatingText
    {
        void Show(Vector3 position, string text, Color color, float height = 0.45f);
    }

    public interface ICameraShake
    {
        void Add(float intensity);
    }

    // Colour goes through a property block so every particle shares one material.
    public sealed class ParticleFx : IParticleFx, ITickable
    {
        private const int MaxLive = 220;
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private sealed class Particle
        {
            public Transform Transform;
            public Renderer Renderer;
            public Vector3 Velocity, Spin;
            public float Life, MaxLife, Size, Gravity;
        }

        private readonly MeshRenderer _prefab;
        private readonly Transform _root;
        private readonly Pool<Particle> _pool;
        private readonly List<Particle> _live = new List<Particle>(128);
        private readonly MaterialPropertyBlock _block = new MaterialPropertyBlock();

        public ParticleFx(MeshRenderer prefab)
        {
            _prefab = prefab;
            _root = new GameObject("Particles").transform;
            _pool = new Pool<Particle>(Create, p => p.Transform.gameObject.SetActive(true),
                p => p.Transform.gameObject.SetActive(false), 48);
        }

        private Particle Create()
        {
            var renderer = Object.Instantiate(_prefab, _root, false);
            renderer.name = _prefab.name;
            return new Particle { Transform = renderer.transform, Renderer = renderer };
        }

        public void Burst(Vector3 position, Color32 color, int count, float speed, float size, float life,
            float gravity = 9f, Vector3 bias = default)
        {
            _block.SetColor(ColorId, (Color)color);
            for (var i = 0; i < count && _live.Count < MaxLive; i++)
            {
                var p = _pool.Get();
                p.Renderer.SetPropertyBlock(_block);
                p.Transform.position = position + Random.insideUnitSphere * size;
                p.Transform.rotation = Random.rotation;
                var dir = Random.insideUnitSphere;
                dir.z = -Mathf.Abs(dir.z) * 0.5f;
                p.Velocity = dir.normalized * speed * Random.Range(0.4f, 1f) + bias;
                p.Spin = Random.insideUnitSphere * 720f;
                p.MaxLife = p.Life = life * Random.Range(0.6f, 1f);
                p.Size = size * Random.Range(0.6f, 1.2f);
                p.Gravity = gravity;
                _live.Add(p);
            }
        }

        public void Tick(float deltaTime)
        {
            for (var i = _live.Count - 1; i >= 0; i--)
            {
                var p = _live[i];
                p.Life -= deltaTime;
                if (p.Life <= 0f)
                {
                    _live.RemoveAt(i);
                    _pool.Release(p);
                    continue;
                }

                p.Velocity.y -= p.Gravity * deltaTime;
                p.Velocity *= 1f - deltaTime * 1.5f;
                p.Transform.position += p.Velocity * deltaTime;
                p.Transform.rotation *= Quaternion.Euler(p.Spin * deltaTime);
                p.Transform.localScale = Vector3.one * (p.Size * Mathf.Clamp01(p.Life / p.MaxLife * 1.5f));
            }
        }
    }

    public sealed class FloatingTextFx : IFloatingText, ITickable
    {
        private sealed class Entry
        {
            public Label Label;
            public float Time, Height;
            public Vector3 Start;
            public Color Color;
        }

        private const float Lifetime = 0.9f;
        private readonly Label _prefab;
        private readonly Transform _root;
        private readonly Pool<Entry> _pool;
        private readonly List<Entry> _live = new List<Entry>();

        // prefab is authored at 1 unit cap height and scaled per message
        public FloatingTextFx(Label prefab)
        {
            _prefab = prefab;
            _root = new GameObject("FloatingText").transform;
            _pool = new Pool<Entry>(() => new Entry { Label = Object.Instantiate(_prefab, _root, false) },
                e => e.Label.gameObject.SetActive(true),
                e => e.Label.gameObject.SetActive(false));
        }

        public void Show(Vector3 position, string text, Color color, float height = 0.45f)
        {
            var e = _pool.Get();
            e.Label.Text = text;
            e.Label.Color = color;
            e.Color = color;
            e.Time = 0f;
            e.Height = height;
            e.Start = new Vector3(position.x, position.y, -2.5f);
            e.Label.transform.position = e.Start;
            _live.Add(e);
        }

        public void Tick(float deltaTime)
        {
            for (var i = _live.Count - 1; i >= 0; i--)
            {
                var e = _live[i];
                e.Time += deltaTime;
                var t = e.Time / Lifetime;
                if (t >= 1f)
                {
                    _live.RemoveAt(i);
                    _pool.Release(e);
                    continue;
                }

                var pop = t < 0.2f ? Ease.OutBack(t / 0.2f) : 1f;
                e.Label.transform.position = e.Start + Vector3.up * (Ease.OutQuad(t) * 0.9f);
                e.Label.transform.localScale = Vector3.one * (e.Height * pop);
                e.Label.Alpha = t > 0.6f ? 1f - (t - 0.6f) / 0.4f : 1f;
            }
        }
    }

    public sealed class CameraShake : ICameraShake, ITickable
    {
        private readonly CameraRig _rig;
        private float _trauma;
        private float _time;

        public CameraShake(CameraRig rig) => _rig = rig;

        public void Add(float intensity) => _trauma = Mathf.Min(1f, _trauma + intensity);

        public void Tick(float deltaTime)
        {
            _time += deltaTime;
            _trauma = Mathf.Max(0f, _trauma - deltaTime * 1.8f);
            var amount = _trauma * _trauma * 0.35f;
            _rig.ShakeOffset = new Vector3(
                (Mathf.PerlinNoise(_time * 25f, 0f) - 0.5f) * 2f * amount,
                (Mathf.PerlinNoise(0f, _time * 25f) - 0.5f) * 2f * amount, 0f);
        }
    }
}
