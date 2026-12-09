using System.Collections.Generic;
using MagnetMayhem.Config;
using MagnetMayhem.Core;
using MagnetMayhem.World;
using UnityEngine;

namespace MagnetMayhem.Gameplay
{
    public interface IItemMotion
    {
        void Step(Item item, float deltaTime);
    }

    public sealed class ItemMotionSystem : ITickable
    {
        private readonly IItemQuery _items;
        private readonly Dictionary<ItemState, IItemMotion> _motions = new Dictionary<ItemState, IItemMotion>();

        public ItemMotionSystem(IItemQuery items) => _items = items;

        public void Register(ItemState state, IItemMotion motion) => _motions[state] = motion;

        public void Tick(float deltaTime)
        {
            var active = _items.Active;
            // Backwards: a motion may despawn the item it is moving.
            for (var i = active.Count - 1; i >= 0; i--)
            {
                if (i >= active.Count) continue;
                var item = active[i];
                if (_motions.TryGetValue(item.State, out var motion)) motion.Step(item, deltaTime);
            }
        }
    }

    public interface IPartSink
    {
        void AddPart(Vector3 position);
    }

    internal static class Ballistics
    {
        public static void Integrate(Item item, float gravity, float deltaTime)
        {
            item.Velocity.y -= gravity * deltaTime;
            item.Position += item.Velocity * deltaTime;
            item.Transform.rotation *= Quaternion.Euler(item.Spin * deltaTime);
        }
    }

    public sealed class BeltMotion : IItemMotion
    {
        private readonly WorldLayout _layout;
        private readonly ConveyorBelt _belt;

        public BeltMotion(WorldLayout layout, ConveyorBelt belt)
        {
            _layout = layout;
            _belt = belt;
        }

        public void Step(Item item, float deltaTime)
        {
            var p = item.Position;
            p.x += _belt.Speed * deltaTime;
            p.y = Mathf.Lerp(p.y, _layout.BeltTopY + item.Radius * 0.7f, 1f - Mathf.Exp(-deltaTime * 20f));
            item.Position = p;
            if (p.x <= _layout.BeltEndX + 0.05f) return;
            item.State = ItemState.Sinking;
            item.Timer = 0f;
            item.Velocity = new Vector3(_belt.Speed, 0.5f, 0f);
            item.Spin = new Vector3(0f, 0f, -200f);
        }
    }

    public sealed class FallingMotion : IItemMotion
    {
        private readonly WorldLayout _layout;
        private readonly Crusher _crusher;
        private readonly IItemLifecycle _lifecycle;
        private readonly float _gravity;

        public FallingMotion(WorldLayout layout, Crusher crusher, IItemLifecycle lifecycle, float gravity)
        {
            _layout = layout;
            _crusher = crusher;
            _lifecycle = lifecycle;
            _gravity = gravity;
        }

        public void Step(Item item, float deltaTime)
        {
            Ballistics.Integrate(item, _gravity, deltaTime);
            var p = item.Position;
            if (_crusher.IsOver(p.x) && p.y < _layout.CrusherMouthY + 0.4f)
            {
                item.State = ItemState.Banked;
                return;
            }

            if (_layout.OverBelt(p.x) && item.Velocity.y < 0f && p.y - item.Radius <= _layout.BeltTopY)
            {
                p.y = _layout.BeltTopY + item.Radius * 0.7f;
                p.z = Mathf.Clamp(p.z, -_layout.BeltHalfDepth + 0.15f, _layout.BeltHalfDepth - 0.15f);
                item.Position = p;
                item.Velocity = Vector3.zero;
                item.Spin = Vector3.zero;
                item.State = ItemState.OnBelt;
                return;
            }

            if (p.y < _layout.KillY) _lifecycle.Despawn(item);
        }
    }

    public sealed class FlungMotion : IItemMotion
    {
        private readonly WorldLayout _layout;
        private readonly IItemLifecycle _lifecycle;
        private readonly float _gravity;

        public FlungMotion(WorldLayout layout, IItemLifecycle lifecycle, float gravity)
        {
            _layout = layout;
            _lifecycle = lifecycle;
            _gravity = gravity;
        }

        public void Step(Item item, float deltaTime)
        {
            item.Timer += deltaTime;
            Ballistics.Integrate(item, _gravity, deltaTime);
            if (item.Timer > 1.1f)
                item.Transform.localScale = Vector3.one * Mathf.Clamp01(1f - (item.Timer - 1.1f) / 0.4f);
            if (item.Timer > 1.5f || item.Position.y < _layout.KillY) _lifecycle.Despawn(item);
        }
    }

    public sealed class SinkingMotion : IItemMotion
    {
        private readonly IItemLifecycle _lifecycle;
        private readonly float _gravity;

        public SinkingMotion(IItemLifecycle lifecycle, float gravity)
        {
            _lifecycle = lifecycle;
            _gravity = gravity;
        }

        public void Step(Item item, float deltaTime)
        {
            item.Timer += deltaTime;
            Ballistics.Integrate(item, _gravity * 0.5f, deltaTime);
            item.Transform.localScale = Vector3.one * Mathf.Clamp01(1f - item.Timer / 0.45f);
            if (item.Timer >= 0.45f) _lifecycle.Despawn(item);
        }
    }

    public sealed class BankedMotion : IItemMotion
    {
        private readonly Crusher _crusher;
        private readonly IItemLifecycle _lifecycle;
        private readonly IPartSink _sink;
        private readonly float _gravity;

        public BankedMotion(Crusher crusher, IItemLifecycle lifecycle, IPartSink sink, float gravity)
        {
            _crusher = crusher;
            _lifecycle = lifecycle;
            _sink = sink;
            _gravity = gravity;
        }

        public void Step(Item item, float deltaTime)
        {
            var mouth = _crusher.Mouth;
            var p = item.Position;
            item.Velocity.x = (mouth.x - p.x) * 7f;
            item.Velocity.z = (mouth.z - p.z) * 7f;
            Ballistics.Integrate(item, _gravity, deltaTime);
            if (item.Position.y > mouth.y - 0.05f) return;
            var at = item.Position;
            _lifecycle.Despawn(item);
            _sink.AddPart(at);
        }
    }
}
