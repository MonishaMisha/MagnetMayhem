using System.Collections.Generic;
using MagnetMayhem.Core;
using UnityEngine;

namespace MagnetMayhem.Gameplay
{
    public interface IItemLifecycle
    {
        Item Spawn(ItemDefinition definition, Vector3 position, Quaternion rotation);
        void Despawn(Item item);
    }

    public interface IItemQuery
    {
        IReadOnlyList<Item> Active { get; }
    }

    public sealed class ItemWorld : IItemLifecycle, IItemQuery
    {
        private readonly Transform _root;
        private readonly Dictionary<ItemDefinition, Pool<Item>> _pools = new Dictionary<ItemDefinition, Pool<Item>>();
        private readonly List<Item> _active = new List<Item>(96);

        public IReadOnlyList<Item> Active => _active;

        public ItemWorld()
        {
            _root = new GameObject("Items").transform;
        }

        public Item Spawn(ItemDefinition definition, Vector3 position, Quaternion rotation)
        {
            if (!_pools.TryGetValue(definition, out var pool))
            {
                pool = new Pool<Item>(() => Create(definition),
                    item => item.Transform.gameObject.SetActive(true),
                    item => item.Transform.gameObject.SetActive(false));
                _pools[definition] = pool;
            }

            var spawned = pool.Get();
            spawned.Transform.SetParent(_root, false);
            spawned.Transform.SetPositionAndRotation(position, rotation);
            spawned.Transform.localScale = Vector3.one;
            spawned.State = ItemState.OnBelt;
            spawned.Velocity = Vector3.zero;
            spawned.Spin = Vector3.zero;
            spawned.Speed = 0f;
            spawned.Timer = 0f;
            _active.Add(spawned);
            return spawned;
        }

        public void Despawn(Item item)
        {
            if (!_active.Remove(item)) return;
            item.Transform.SetParent(_root, false);
            _pools[item.Definition].Release(item);
        }

        public void DespawnAll()
        {
            for (var i = _active.Count - 1; i >= 0; i--) Despawn(_active[i]);
        }

        private Item Create(ItemDefinition definition)
        {
            var go = Object.Instantiate(definition.Prefab, _root, false);
            go.name = definition.name;
            return new Item(definition, go.transform);
        }
    }
}
