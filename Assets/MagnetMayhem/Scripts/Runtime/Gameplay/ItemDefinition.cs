using UnityEngine;

namespace MagnetMayhem.Gameplay
{
    [CreateAssetMenu(fileName = "Item", menuName = "Magnet Mayhem/Item Definition")]
    public sealed class ItemDefinition : ScriptableObject
    {
        [SerializeField] private GameObject _prefab;
        [SerializeField] private ItemKind _kind = ItemKind.Scrap;
        [Tooltip("Collision radius used for catching and for stacking on the clump.")]
        [SerializeField, Min(0.01f)] private float _radius = 0.2f;

        public GameObject Prefab => _prefab;
        public ItemKind Kind => _kind;
        public float Radius => _radius;
        public bool IsHazard => _kind != ItemKind.Scrap;
    }
}
