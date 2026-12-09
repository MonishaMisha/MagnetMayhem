using MagnetMayhem.Config;
using MagnetMayhem.Core;
using UnityEngine;

namespace MagnetMayhem.World
{
    public interface IMagnet
    {
        float X { get; }
        bool IsOn { get; }
        float Velocity { get; }
        Vector3 Anchor { get; }
    }

    public sealed class Crane : MonoBehaviour, IMagnet, ITickable
    {
        [Header("Parts")]
        [SerializeField] private Transform _trolley;
        [SerializeField] private Transform _magnet;
        [SerializeField] private MeshRenderer _plate;
        [SerializeField] private Transform _field;
        [SerializeField] private Transform[] _rings;

        [Header("Look")]
        [SerializeField] private Material _plateOff;
        [SerializeField] private Material _plateOn;
        [Tooltip("Where items stick, relative to the magnet pivot.")]
        [SerializeField] private float _anchorDrop = 0.22f;
        [SerializeField] private float _maxSwayDegrees = 12f;
        [SerializeField] private float _ringsPerSecond = 1.6f;

        private WorldLayout _layout;
        private float _range;
        private float _fieldAmount;
        private float _time;
        private float _sway;

        public Transform Root => transform;
        public float X { get; private set; }
        public bool IsOn { get; private set; }
        public float Velocity { get; private set; }
        public Vector3 Anchor => _magnet.position + Vector3.down * _anchorDrop;

        public void Init(WorldLayout layout, float range)
        {
            _layout = layout;
            _range = range;
            X = 0f;
            Tick(0f);
        }

        public void SetOn(bool on) => IsOn = on;

        public void MoveToward(float targetX, float speed, float deltaTime)
        {
            targetX = Mathf.Clamp(targetX, _layout.MagnetMinX, _layout.MagnetMaxX);
            var previous = X;
            X = Mathf.MoveTowards(X, targetX, speed * deltaTime);
            X = Mathf.Lerp(X, targetX, 1f - Mathf.Exp(-deltaTime * 4f));
            Velocity = deltaTime > 0f ? (X - previous) / deltaTime : 0f;
        }

        public void Idle(float deltaTime) => Velocity = Mathf.Lerp(Velocity, 0f, 1f - Mathf.Exp(-deltaTime * 10f));

        public void ResetPosition(float x)
        {
            X = x;
            Velocity = 0f;
        }

        public void Tick(float deltaTime)
        {
            _time += deltaTime;
            _sway = Mathf.Lerp(_sway, -Velocity * 2.2f, 1f - Mathf.Exp(-deltaTime * 6f));
            _trolley.localPosition = new Vector3(X, _layout.RailY, 0f);
            var hum = IsOn ? Mathf.Sin(_time * 60f) * 0.012f : 0f;
            _magnet.localPosition = new Vector3(X + hum, _layout.MagnetY, 0f);
            _magnet.localRotation = Quaternion.Euler(0f, 0f, Mathf.Clamp(_sway, -_maxSwayDegrees, _maxSwayDegrees));

            _fieldAmount = Mathf.MoveTowards(_fieldAmount, IsOn ? 1f : 0f, deltaTime * 8f);
            _plate.sharedMaterial = IsOn ? _plateOn : _plateOff;
            var fieldVisible = _fieldAmount > 0.01f;
            var flicker = 0.85f + Mathf.Sin(_time * 40f) * 0.15f;
            var fieldHeight = _layout.MagnetY - _layout.BeltTopY;
            _field.gameObject.SetActive(fieldVisible);
            _field.localScale = new Vector3(_range * _fieldAmount * flicker, fieldHeight, 0.6f * _fieldAmount);

            for (var i = 0; i < _rings.Length; i++)
            {
                var ring = _rings[i];
                ring.gameObject.SetActive(fieldVisible);
                if (!fieldVisible) continue;
                var t = Mathf.Repeat(_time * _ringsPerSecond + i / (float)_rings.Length, 1f);
                ring.localPosition = new Vector3(0f, -Mathf.Lerp(fieldHeight, 0.15f, t), 0f);
                var width = Mathf.Lerp(_range * 2f, 0.8f, t) * _fieldAmount;
                ring.localScale = new Vector3(width, 1f, width * 0.35f);
            }
        }
    }
}
