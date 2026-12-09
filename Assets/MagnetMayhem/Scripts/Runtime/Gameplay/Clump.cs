using System.Collections.Generic;
using MagnetMayhem.Core;
using MagnetMayhem.World;
using UnityEngine;

namespace MagnetMayhem.Gameplay
{
    public interface IClump
    {
        int Count { get; }
        Vector3 Center { get; }
        float Radius { get; }
        void Attach(Item item);

        // flings the outer layer off, returns how many were lost
        int KnockOff(float fraction);
    }

    public sealed class Clump : IClump, ITickable
    {
        private readonly IMagnet _magnet;
        private readonly Transform _root;
        private readonly List<Item> _items = new List<Item>(64);
        private float _wobble;
        private float _time;

        public int Count => _items.Count;
        public Vector3 Center => _root.position;
        public float Radius => ShellRadius(_items.Count);

        public Clump(IMagnet magnet)
        {
            _magnet = magnet;
            _root = new GameObject("Clump").transform;
            _root.position = magnet.Anchor;
        }

        private static float ShellRadius(int index) => 0.22f + 0.075f * Mathf.Sqrt(index);

        public void Attach(Item item)
        {
            var radius = ShellRadius(_items.Count);
            var direction = item.Position - _root.position;
            if (direction.sqrMagnitude < 0.0001f) direction = Vector3.down;
            direction.Normalize();
            direction.y = Mathf.Min(direction.y, 0.15f); // never above the magnet plate
            direction.z *= 0.6f; // keep the ball readable from the front
            direction = (direction + Random.insideUnitSphere * 0.25f).normalized;
            if (direction.y > 0.15f) direction.y = 0.15f;

            item.State = ItemState.Attached;
            item.Transform.SetParent(_root, true);
            item.LocalSlot = _root.InverseTransformDirection(direction.normalized) * radius;
            item.Velocity = Vector3.zero;
            _items.Add(item);
        }

        public int KnockOff(float fraction)
        {
            if (_items.Count == 0) return 0;
            var lose = Mathf.Clamp(Mathf.CeilToInt(_items.Count * fraction), 1, _items.Count);
            for (var i = 0; i < lose; i++)
            {
                var item = _items[_items.Count - 1];
                _items.RemoveAt(_items.Count - 1);
                var outward = (item.Position - _root.position).normalized;
                item.Transform.SetParent(null, true);
                item.State = ItemState.Flung;
                item.Timer = 0f;
                item.Velocity = outward * Random.Range(3f, 5.5f) + Vector3.up * Random.Range(2f, 4.5f);
                item.Velocity.z = Mathf.Min(item.Velocity.z, 0f) - 1f; // towards the camera reads better
                item.Spin = Random.insideUnitSphere * 720f;
            }

            return lose;
        }

        // caller decides where the items go
        public void ReleaseAll(List<Item> into)
        {
            foreach (var item in _items)
            {
                item.Transform.SetParent(null, true);
                item.Velocity = new Vector3(_magnet.Velocity * 0.35f, -0.5f, 0f) +
                                Random.insideUnitSphere * 0.6f;
                item.Spin = Random.insideUnitSphere * 240f;
                item.Timer = 0f;
                into.Add(item);
            }

            _items.Clear();
        }

        public void Tick(float deltaTime)
        {
            _time += deltaTime;
            _root.position = _magnet.Anchor;
            _wobble = Mathf.Lerp(_wobble, -_magnet.Velocity * 3f, 1f - Mathf.Exp(-deltaTime * 5f));
            _root.rotation = Quaternion.Euler(Mathf.Sin(_time * 3f) * 2f, _time * 25f, Mathf.Clamp(_wobble, -20f, 20f));
            var snap = 1f - Mathf.Exp(-deltaTime * 14f);
            foreach (var item in _items)
                item.Transform.localPosition = Vector3.Lerp(item.Transform.localPosition, item.LocalSlot, snap);
        }
    }
}
