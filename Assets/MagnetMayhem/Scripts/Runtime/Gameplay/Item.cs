using UnityEngine;

namespace MagnetMayhem.Gameplay
{
    public enum ItemKind { Scrap, Bomb, Glass }

    public enum ItemState
    {
        OnBelt,   // riding the conveyor
        Pulled,   // flying up towards the magnet
        Attached, // stuck to the clump
        Falling,  // dropped (magnet released away from the crusher)
        Flung,    // knocked off the clump by a hazard
        Banked,   // dropping into the crusher
        Sinking   // fell off the end of the belt
    }

    public sealed class Item
    {
        public readonly ItemDefinition Definition;
        public readonly Transform Transform;

        public ItemState State;
        public Vector3 Velocity;
        public Vector3 Spin;
        public float Speed;
        public float Timer;
        public Vector3 LocalSlot;

        public Item(ItemDefinition definition, Transform transform)
        {
            Definition = definition;
            Transform = transform;
        }

        public Vector3 Position
        {
            get => Transform.position;
            set => Transform.position = value;
        }

        public float Radius => Definition.Radius;
    }
}
