using System.Collections.Generic;
using MagnetMayhem.Config;
using UnityEngine;

namespace MagnetMayhem.Gameplay
{
    public interface ICatchEffects
    {
        ICatchEffect For(ItemKind kind);
    }

    public sealed class ItemCatalog : ICatchEffects
    {
        private readonly List<ItemDefinition> _scrap = new List<ItemDefinition>();
        private readonly List<ItemDefinition> _bombs = new List<ItemDefinition>();
        private readonly List<ItemDefinition> _glass = new List<ItemDefinition>();
        private readonly ICatchEffect _attach = new AttachToClumpEffect();
        private readonly ICatchEffect _knockOff;
        private readonly SpawnSettings _spawn;

        public ItemCatalog(IEnumerable<ItemDefinition> definitions, SpawnSettings spawn, GameplaySettings gameplay)
        {
            _spawn = spawn;
            _knockOff = new KnockOffEffect(gameplay.HazardKnockFraction);
            foreach (var definition in definitions)
            {
                switch (definition.Kind)
                {
                    case ItemKind.Bomb: _bombs.Add(definition); break;
                    case ItemKind.Glass: _glass.Add(definition); break;
                    default: _scrap.Add(definition); break;
                }
            }
        }

        public ICatchEffect For(ItemKind kind) => kind == ItemKind.Scrap ? _attach : _knockOff;

        public ItemDefinition Pick(bool allowHazards)
        {
            var bombWeight = allowHazards && _bombs.Count > 0 ? _spawn.BombWeight : 0f;
            var glassWeight = allowHazards && _glass.Count > 0 ? _spawn.GlassWeight : 0f;
            var roll = Random.value * (_spawn.ScrapWeight + bombWeight + glassWeight);
            if ((roll -= bombWeight) < 0f) return RandomOf(_bombs);
            if ((roll -= glassWeight) < 0f) return RandomOf(_glass);
            return RandomOf(_scrap);
        }

        private static ItemDefinition RandomOf(List<ItemDefinition> list) => list[Random.Range(0, list.Count)];
    }
}
