using MagnetMayhem.Config;
using MagnetMayhem.Core;
using UnityEngine;

namespace MagnetMayhem.World
{
    public sealed class ConveyorBelt : MonoBehaviour, ITickable
    {
        [Tooltip("Slats that scroll along the belt top, evenly spaced over its length.")]
        [SerializeField] private Transform[] _slats;
        [SerializeField] private Transform[] _rollers;
        [SerializeField] private float _rollerRadius = 0.17f;
        [Tooltip("How far the belt extends to the left of WorldLayout.BeltStartX (off screen).")]
        [SerializeField] private float _overhangLeft = 1.5f;
        [SerializeField] private float _slatHeightOffset = -0.02f;

        private WorldLayout _layout;
        private float _offset;

        public Transform Root => transform;
        public float Speed { get; set; }
        public float TopY => _layout.BeltTopY;
        public float StartX => _layout.BeltStartX;
        public float EndX => _layout.BeltEndX;

        public void Init(WorldLayout layout, float speed)
        {
            _layout = layout;
            Speed = speed;
            Tick(0f);
        }

        public void Tick(float deltaTime)
        {
            var start = _layout.BeltStartX - _overhangLeft;
            var spacing = (_layout.BeltEndX - start) / _slats.Length;
            _offset = Mathf.Repeat(_offset + Speed * deltaTime, spacing);
            for (var i = 0; i < _slats.Length; i++)
                _slats[i].localPosition =
                    new Vector3(start + i * spacing + _offset, _layout.BeltTopY + _slatHeightOffset, 0f);

            var spin = Quaternion.Euler(0f, 0f, -Speed * deltaTime / _rollerRadius * Mathf.Rad2Deg);
            foreach (var roller in _rollers) roller.localRotation *= spin;
        }
    }
}
