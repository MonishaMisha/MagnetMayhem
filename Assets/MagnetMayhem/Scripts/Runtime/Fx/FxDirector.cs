using System;
using MagnetMayhem.Core;
using MagnetMayhem.Gameplay;
using MagnetMayhem.Rendering;
using MagnetMayhem.World;
using UnityEngine;

namespace MagnetMayhem.Fx
{
    public sealed class FxDirector : IDisposable
    {
        private readonly IEventBus _events;
        private readonly IParticleFx _particles;
        private readonly IFloatingText _text;
        private readonly ICameraShake _shake;
        private readonly Crusher _crusher;
        private readonly string _lossLabel;

        public FxDirector(IEventBus events, IParticleFx particles, IFloatingText text, ICameraShake shake,
            Crusher crusher, float knockFraction)
        {
            _lossLabel = "-" + Mathf.RoundToInt(knockFraction * 100f) + "%!";
            _events = events;
            _particles = particles;
            _text = text;
            _shake = shake;
            _crusher = crusher;
            _events.Subscribe<ItemCaught>(OnCaught);
            _events.Subscribe<HazardHit>(OnHazard);
            _events.Subscribe<PartBanked>(OnBanked);
            _events.Subscribe<ClumpReleased>(OnReleased);
            _events.Subscribe<FinaleBeat>(OnFinale);
        }

        private void OnCaught(ItemCaught e) => _particles.Burst(e.Position, Palette.Cyan, 3, 2f, 0.05f, 0.25f, 0f);

        private void OnHazard(HazardHit e)
        {
            if (e.Kind == ItemKind.Bomb)
            {
                _particles.Burst(e.Position, Palette.Orange, 18, 6f, 0.14f, 0.6f, 2f);
                _particles.Burst(e.Position, Palette.Yellow, 12, 4f, 0.1f, 0.45f, 2f);
                _particles.Burst(e.Position, Palette.Iron, 10, 3f, 0.16f, 0.8f, 6f);
                _shake.Add(0.7f);
            }
            else
            {
                _particles.Burst(e.Position, Palette.BottleGreen, 22, 5f, 0.07f, 0.7f, 10f);
                _particles.Burst(e.Position, Palette.White, 8, 4f, 0.05f, 0.5f, 10f);
                _shake.Add(0.35f);
            }

            var message = e.LostCount > 0 ? _lossLabel : e.Kind == ItemKind.Bomb ? "BOOM!" : "CRASH!";
            _text.Show(e.Position + Vector3.up * 0.4f, message, Palette.Red, 0.55f);
        }

        private void OnBanked(PartBanked e)
        {
            _crusher.Kick(0.35f);
            _particles.Burst(_crusher.Mouth + Vector3.up * 0.1f, Palette.Yellow, 3, 3.5f, 0.06f, 0.4f, 9f,
                Vector3.up * 2.5f);
            _shake.Add(0.06f);
        }

        private void OnReleased(ClumpReleased e)
        {
            if (!e.OverCrusher) return;
            _text.Show(_crusher.Mouth + Vector3.up * 1.4f, "+" + e.Count, Palette.Yellow, 0.7f);
        }

        private void OnFinale(FinaleBeat e)
        {
            switch (e.Kind)
            {
                case FinaleBeatKind.Rumble:
                    _crusher.Kick(1.5f);
                    _shake.Add(0.3f);
                    break;
                case FinaleBeatKind.PartsBurst:
                    _particles.Burst(e.Position, Palette.Yellow, 24, 6f, 0.1f, 0.7f, 6f, Vector3.up * 3f);
                    _shake.Add(0.4f);
                    break;
                case FinaleBeatKind.PartSnap:
                    _particles.Burst(e.Position, Palette.Cyan, 3, 2.5f, 0.06f, 0.3f, 0f);
                    break;
                case FinaleBeatKind.PowerUp:
                    _particles.Burst(e.Position, Palette.Cyan, 30, 7f, 0.09f, 0.7f, 0f);
                    _text.Show(e.Position + Vector3.up * 0.6f, "ROBOT ONLINE!", Palette.Cyan, 0.6f);
                    _shake.Add(0.35f);
                    break;
                case FinaleBeatKind.MonsterHop:
                    _particles.Burst(e.Position, new Color32(120, 110, 150, 255), 5, 2f, 0.1f, 0.4f, 4f);
                    _shake.Add(0.1f);
                    break;
                case FinaleBeatKind.MonsterRoar:
                    _text.Show(e.Position + Vector3.up * 2.1f, "GRRRR!", Palette.MonsterBelly, 0.6f);
                    break;
                case FinaleBeatKind.Stomp:
                    _particles.Burst(e.Position, new Color32(150, 140, 180, 255), 30, 7f, 0.16f, 0.8f, 5f,
                        Vector3.up * 1.5f);
                    _particles.Burst(e.Position, Palette.MonsterSkin, 16, 6f, 0.12f, 0.8f, 9f, Vector3.up * 3f);
                    _text.Show(e.Position + Vector3.up * 1.6f, "STOMP!", Palette.Yellow, 0.9f);
                    _shake.Add(1f);
                    break;
                case FinaleBeatKind.Victory:
                    _particles.Burst(e.Position, Palette.Yellow, 30, 8f, 0.08f, 1.1f, 6f, Vector3.up * 4f);
                    _particles.Burst(e.Position, Palette.Green, 20, 8f, 0.08f, 1.1f, 6f, Vector3.up * 4f);
                    break;
            }
        }

        public void Dispose()
        {
            _events.Unsubscribe<ItemCaught>(OnCaught);
            _events.Unsubscribe<HazardHit>(OnHazard);
            _events.Unsubscribe<PartBanked>(OnBanked);
            _events.Unsubscribe<ClumpReleased>(OnReleased);
            _events.Unsubscribe<FinaleBeat>(OnFinale);
        }
    }
}
