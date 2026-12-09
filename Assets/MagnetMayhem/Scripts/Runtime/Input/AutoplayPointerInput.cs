using System.Collections.Generic;
using MagnetMayhem.Gameplay;
using UnityEngine;

namespace MagnetMayhem.Input
{
    // Demo bot for ?autoplay=1. Drives the same pointer interface as a finger.
    public sealed class AutoplayPointerInput : IPointerInput
    {
        private enum Plan { Wait, Collect, Bank, Cooldown }

        private const float CollectX = -1.3f;
        private const int BankAt = 6;

        private readonly IAutoplayWorldView _world;
        private readonly Camera _camera;
        private readonly float _magnetY;
        private readonly List<BeltItemInfo> _belt = new List<BeltItemInfo>(64);
        private Plan _plan = Plan.Wait;
        private float _timer;
        private bool _wasDown;

        public bool IsDown { get; private set; }
        public bool Pressed { get; private set; }
        public bool Released { get; private set; }
        public Vector2 Position { get; private set; }

        public AutoplayPointerInput(IAutoplayWorldView world, Camera camera, float magnetY)
        {
            _world = world;
            _camera = camera;
            _magnetY = magnetY;
        }

        public void Tick(float deltaTime)
        {
            _timer += deltaTime;
            var targetX = _world.MagnetX;
            var down = false;

            if (!_world.IsPlaying)
            {
                // Tutorial: wait a moment, then "touch" to start. Elsewhere (fail/end card) stay idle.
                if (_plan != Plan.Wait) { _plan = Plan.Wait; _timer = 0f; }
                down = _timer > 1.6f && _timer < 1.7f;
                targetX = CollectX;
            }
            else
            {
                if (_plan == Plan.Wait) _plan = Plan.Collect;
                switch (_plan)
                {
                    case Plan.Collect:
                        targetX = CollectX;
                        down = !HazardNear(_world.MagnetX, _world.MagnetRange + 0.1f);
                        if (_world.ClumpCount >= BankAt ||
                            (_world.ClumpCount >= 2 && HazardNear(_world.MagnetX, _world.MagnetRange + 0.5f)) ||
                            (_world.ClumpCount > 0 && _world.TimeRemaining < 2.5f))
                            _plan = Plan.Bank;
                        break;
                    case Plan.Bank:
                        targetX = _world.CrusherX;
                        down = true;
                        if (Mathf.Abs(_world.MagnetX - _world.CrusherX) < 0.25f)
                        {
                            down = false;
                            _plan = Plan.Cooldown;
                            _timer = 0f;
                        }

                        break;
                    case Plan.Cooldown:
                        down = false;
                        if (_timer > 0.35f) _plan = Plan.Collect;
                        break;
                }
            }

            Pressed = down && !_wasDown;
            Released = !down && _wasDown;
            IsDown = down;
            _wasDown = down;
            var screen = _camera.WorldToScreenPoint(new Vector3(targetX, _magnetY, 0f));
            Position = new Vector2(screen.x, screen.y);
        }

        private bool HazardNear(float x, float distance)
        {
            _world.CollectBeltItems(_belt);
            foreach (var item in _belt)
                if (item.IsHazard && Mathf.Abs(item.X - x) < distance)
                    return true;
            return false;
        }
    }
}
