using System;
using MagnetMayhem.Core;
using MagnetMayhem.Input;
using MagnetMayhem.Rendering;
using UnityEngine;

namespace MagnetMayhem.UI
{
    [DisallowMultipleComponent]
    public sealed class UiButton : MonoBehaviour, IUiHitTarget
    {
        [SerializeField] private SpriteRenderer _background;
        [SerializeField] private SpriteRenderer _shadow;
        [SerializeField] private Label _label;
        [SerializeField] private Vector2 _size = new Vector2(2.4f, 0.8f);
        [Tooltip("Higher wins when buttons overlap.")]
        [SerializeField] private int _priority;
        [Tooltip("Idle pulse strength (0 = none).")]
        [SerializeField, Min(0f)] private float _pulse;
        [Tooltip("Extra touch area around the visible button, in UI units.")]
        [SerializeField] private Vector2 _touchPadding = new Vector2(0.1f, 0.1f);

        private Action _onClick;
        private IEventBus _events;
        private float _punch;

        public int Priority => _priority;
        public Label Label => _label;

        public bool Visible
        {
            get => gameObject.activeSelf;
            set => gameObject.SetActive(value);
        }

        public bool IsInteractable => gameObject.activeInHierarchy;

        public void Bind(Action onClick, IEventBus events)
        {
            _onClick = onClick;
            _events = events;
            ApplySize();
        }

        public void SetSize(Vector2 size)
        {
            _size = size;
            ApplySize();
        }

        public bool Contains(Vector2 point)
        {
            var center = (Vector2)transform.position;
            var half = _size * 0.5f * transform.lossyScale.x + _touchPadding;
            return Mathf.Abs(point.x - center.x) <= half.x && Mathf.Abs(point.y - center.y) <= half.y;
        }

        public void Click()
        {
            _punch = 1f;
            _events?.Publish(new UiClicked());
            _onClick?.Invoke();
        }

        public void Tick(float deltaTime, float time)
        {
            _punch = Mathf.Max(0f, _punch - deltaTime * 6f);
            var pulse = 1f + Mathf.Sin(time * 7f) * 0.06f * _pulse;
            transform.localScale = Vector3.one * (pulse - _punch * 0.12f);
        }

        private void ApplySize()
        {
            if (_background != null) _background.size = _size;
            if (_shadow != null) _shadow.size = _size;
        }

#if UNITY_EDITOR
        // can't resize renderers inside OnValidate (SendMessage warning), so do it next editor tick
        private void OnValidate() => UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this != null) ApplySize();
        };
#endif
    }
}
