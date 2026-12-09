using System.Collections.Generic;
using System.Text;
using MagnetMayhem.Finale;
using MagnetMayhem.Gameplay;
using MagnetMayhem.Rendering;
using MagnetMayhem.UI;
using MagnetMayhem.World;
using UnityEngine;

namespace MagnetMayhem.Config
{
    [CreateAssetMenu(fileName = "PrefabCatalog", menuName = "Magnet Mayhem/Prefab Catalog")]
    public sealed class PrefabCatalog : ScriptableObject
    {
        [Header("UI")]
        [SerializeField] private UiRoot _ui;

        [Header("World")]
        [SerializeField] private CameraRig _camera;
        [SerializeField] private GameObject _scenery;
        [SerializeField] private ConveyorBelt _belt;
        [SerializeField] private Crusher _crusher;
        [SerializeField] private Crane _crane;

        [Header("Items")]
        [Tooltip("Everything that can ride the belt. Spawn weights per kind are in GameConfig.Spawn.")]
        [SerializeField] private ItemDefinition[] _items;

        [Header("Finale")]
        [SerializeField] private Robot _robot;
        [SerializeField] private Monster _monster;

        [Header("Fx")]
        [SerializeField] private Label _floatingText;
        [SerializeField] private MeshRenderer _particle;

        public UiRoot Ui => _ui;
        public CameraRig Camera => _camera;
        public GameObject Scenery => _scenery;
        public ConveyorBelt Belt => _belt;
        public Crusher Crusher => _crusher;
        public Crane Crane => _crane;
        public IReadOnlyList<ItemDefinition> Items => _items;
        public Robot Robot => _robot;
        public Monster Monster => _monster;
        public Label FloatingText => _floatingText;
        public MeshRenderer Particle => _particle;

        public bool Validate(out string missing)
        {
            var sb = new StringBuilder();
            Check(sb, _ui, "Ui");
            Check(sb, _camera, "Camera");
            Check(sb, _scenery, "Scenery");
            Check(sb, _belt, "Belt");
            Check(sb, _crusher, "Crusher");
            Check(sb, _crane, "Crane");
            Check(sb, _robot, "Robot");
            Check(sb, _monster, "Monster");
            Check(sb, _floatingText, "FloatingText");
            Check(sb, _particle, "Particle");
            ValidateItems(sb);
            missing = sb.ToString().Trim();
            return missing.Length == 0;
        }

        private void ValidateItems(StringBuilder sb)
        {
            var hasScrap = false;
            for (var i = 0; _items != null && i < _items.Length; i++)
            {
                var item = _items[i];
                if (item == null) sb.Append(" Items[" + i + "]");
                else if (item.Prefab == null) sb.Append(" " + item.name + ".Prefab");
                else hasScrap |= item.Kind == ItemKind.Scrap;
            }

            if (!hasScrap) sb.Append(" Items(at least one Scrap)");
        }

        private static void Check(StringBuilder sb, Object value, string name)
        {
            if (value == null) sb.Append(' ').Append(name);
        }
    }
}
