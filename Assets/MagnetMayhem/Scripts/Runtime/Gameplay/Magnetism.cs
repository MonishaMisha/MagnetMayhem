using System.Collections.Generic;
using MagnetMayhem.Config;
using MagnetMayhem.Core;
using MagnetMayhem.Input;
using MagnetMayhem.World;
using UnityEngine;

namespace MagnetMayhem.Gameplay
{
    // No physics here: items under a live magnet just accelerate towards the clump.
    public sealed class MagnetAttractor : IItemMotion, ITickable, ICatchContext
    {
        private readonly IMagnet _magnet;
        private readonly IItemQuery _items;
        private readonly ICatchEffects _effects;
        private readonly GameplaySettings _settings;

        public IClump Clump { get; }
        public IItemLifecycle Items { get; }
        public IEventBus Events { get; }

        public MagnetAttractor(IMagnet magnet, IClump clump, IItemQuery items, IItemLifecycle lifecycle,
            ICatchEffects effects, IEventBus events, GameplaySettings settings)
        {
            _magnet = magnet;
            _effects = effects;
            Clump = clump;
            _items = items;
            Items = lifecycle;
            Events = events;
            _settings = settings;
        }

        public float EffectiveRange => _settings.MagnetRange + Clump.Radius * 0.35f;

        public void Tick(float deltaTime)
        {
            if (!_magnet.IsOn) return;
            var range = EffectiveRange;
            var anchor = _magnet.Anchor;
            foreach (var item in _items.Active)
            {
                if (item.State != ItemState.OnBelt && item.State != ItemState.Falling) continue;
                var p = item.Position;
                if (p.y > anchor.y || Mathf.Abs(p.x - _magnet.X) > range) continue;
                item.State = ItemState.Pulled;
                item.Speed = _settings.PullStartSpeed;
                item.Spin = Random.insideUnitSphere * 500f;
            }
        }

        public void Step(Item item, float deltaTime)
        {
            if (!_magnet.IsOn)
            {
                item.State = ItemState.Falling;
                item.Velocity *= 0.3f;
                return;
            }

            var target = Clump.Center;
            var toTarget = target - item.Position;
            var distance = toTarget.magnitude;
            if (distance <= Clump.Radius + item.Radius * 0.6f)
            {
                _effects.For(item.Definition.Kind).OnCaught(item, this);
                return;
            }

            item.Speed += _settings.PullAcceleration * deltaTime;
            var step = Mathf.Min(distance, item.Speed * deltaTime);
            item.Velocity = toTarget / distance * item.Speed;
            item.Position += toTarget / distance * step;
            item.Transform.rotation *= Quaternion.Euler(item.Spin * deltaTime);
        }
    }

    public sealed class MagnetController
    {
        private readonly Crane _crane;
        private readonly Clump _clump;
        private readonly Crusher _crusher;
        private readonly CameraRig _camera;
        private readonly IEventBus _events;
        private readonly GameplaySettings _settings;
        private readonly List<Item> _released = new List<Item>(64);

        public MagnetController(Crane crane, Clump clump, Crusher crusher, CameraRig camera, IEventBus events,
            GameplaySettings settings)
        {
            _crane = crane;
            _clump = clump;
            _crusher = crusher;
            _camera = camera;
            _events = events;
            _settings = settings;
        }

        public void Tick(IGameplayInput input, float deltaTime)
        {
            if (input.Held)
            {
                if (!_crane.IsOn) SetMagnet(true);
                _crane.MoveToward(_camera.ScreenToWorldX(input.ScreenPosition), _settings.MagnetFollowSpeed,
                    deltaTime);
            }
            else
            {
                if (_crane.IsOn) Release();
                _crane.Idle(deltaTime);
            }
        }

        // drops into the crusher if we're over it
        public void Release()
        {
            SetMagnet(false);
            _released.Clear();
            _clump.ReleaseAll(_released);
            if (_released.Count == 0) return;

            var overCrusher = _crusher.IsOver(_crane.X);
            foreach (var item in _released) item.State = overCrusher ? ItemState.Banked : ItemState.Falling;
            _events.Publish(new ClumpReleased
            {
                Position = _clump.Center,
                Count = _released.Count,
                OverCrusher = overCrusher
            });
        }

        private void SetMagnet(bool on)
        {
            _crane.SetOn(on);
            _events.Publish(new MagnetToggled { On = on });
        }
    }

    public sealed class ProgressTracker : IPartSink
    {
        private readonly IEventBus _events;

        public int Banked { get; private set; }
        public int Target { get; }
        public float Normalized => Mathf.Clamp01(Banked / (float)Target);
        public bool IsComplete => Banked >= Target;

        public ProgressTracker(int target, IEventBus events)
        {
            Target = Mathf.Max(1, target);
            _events = events;
        }

        public void Reset() => Banked = 0;

        public void AddPart(Vector3 position)
        {
            Banked++;
            _events.Publish(new PartBanked { Position = position, Total = Banked, Target = Target });
        }
    }

    public sealed class AttemptTimer
    {
        public float Duration { get; }
        public float Remaining { get; private set; }
        public bool Expired => Remaining <= 0f;

        public AttemptTimer(float duration)
        {
            Duration = duration;
            Remaining = duration;
        }

        public void Reset() => Remaining = Duration;
        public void Tick(float deltaTime) => Remaining = Mathf.Max(0f, Remaining - deltaTime);
    }

    public sealed class Spawner
    {
        private readonly ItemCatalog _catalog;
        private readonly IItemLifecycle _lifecycle;
        private readonly WorldLayout _layout;
        private readonly SpawnSettings _settings;
        private float _cooldown;
        private float _elapsed;
        private bool _lastWasHazard;

        public Spawner(ItemCatalog catalog, IItemLifecycle lifecycle, WorldLayout layout, SpawnSettings settings)
        {
            _catalog = catalog;
            _lifecycle = lifecycle;
            _layout = layout;
            _settings = settings;
        }

        public void Reset()
        {
            _elapsed = 0f;
            _cooldown = 0f;
            _lastWasHazard = false;
        }

        // fill the belt up front so the first frame already looks busy
        public void Prefill(float beltSpeed)
        {
            var spacing = _settings.Interval * beltSpeed;
            for (var x = _layout.BeltStartX + 0.6f; x < _layout.BeltEndX - 0.3f; x += spacing)
                SpawnAt(x, _catalog.Pick(false));
        }

        public void Tick(float deltaTime)
        {
            _elapsed += deltaTime;
            _cooldown -= deltaTime;
            if (_cooldown > 0f) return;
            _cooldown = _settings.Interval + Random.Range(-_settings.Jitter, _settings.Jitter);
            var allowHazards = _elapsed > _settings.SafeIntroSeconds && !_lastWasHazard;
            var definition = _catalog.Pick(allowHazards);
            _lastWasHazard = definition.IsHazard;
            SpawnAt(_layout.BeltStartX, definition);
        }

        private void SpawnAt(float x, ItemDefinition definition)
        {
            var z = Random.Range(-_layout.BeltHalfDepth + 0.2f, _layout.BeltHalfDepth - 0.2f);
            var position = new Vector3(x, _layout.BeltTopY + definition.Radius * 0.7f, z);
            _lifecycle.Spawn(definition, position, Quaternion.Euler(0f, Random.Range(-40f, 40f), 0f));
        }
    }
}
