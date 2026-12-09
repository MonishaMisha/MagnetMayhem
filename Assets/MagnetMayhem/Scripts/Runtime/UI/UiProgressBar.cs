using UnityEngine;

namespace MagnetMayhem.UI
{
    [DisallowMultipleComponent]
    public sealed class UiProgressBar : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer _back;
        [SerializeField] private SpriteRenderer _fill;
        [SerializeField] private SpriteRenderer _shine;
        [SerializeField, Min(0.1f)] private float _width = 3f;
        [SerializeField, Min(0.1f)] private float _height = 0.42f;
        [SerializeField, Min(0f)] private float _inset = 0.07f;
        [Tooltip("How fast the fill catches up with the real value (fraction per second).")]
        [SerializeField, Min(0.01f)] private float _fillSpeed = 1.5f;

        private float _shown;

        public void SetWidth(float width)
        {
            _width = width;
            Apply();
        }

        public void SetValue(float value, float deltaTime, bool instant = false)
        {
            _shown = instant ? value : Mathf.MoveTowards(_shown, value, deltaTime * _fillSpeed);
            Apply();
        }

        private void Apply()
        {
            if (_back == null || _fill == null || _shine == null) return;
            _back.size = new Vector2(_width, _height);
            var inner = _width - _inset * 2f;
            var h = _height - _inset * 2f;
            var w = Mathf.Max(h, inner * _shown); // a sliced pill can't be narrower than it is tall
            _fill.enabled = _shown > 0.001f;
            _fill.size = new Vector2(w, h);
            _fill.transform.localPosition = new Vector3(-inner * 0.5f + w * 0.5f, 0f, 0f);
            _shine.enabled = _fill.enabled;
            _shine.size = new Vector2(Mathf.Max(0.1f, w - 0.1f), h * 0.35f);
            _shine.transform.localPosition = new Vector3(-inner * 0.5f + w * 0.5f, h * 0.2f, 0f);
        }

#if UNITY_EDITOR
        [Tooltip("Editor preview only.")]
        [SerializeField, Range(0f, 1f)] private float _previewValue = 0.6f;

        // can't resize renderers inside OnValidate (SendMessage warning), so do it next editor tick
        private void OnValidate() => UnityEditor.EditorApplication.delayCall += () =>
        {
            if (this == null || Application.isPlaying) return;
            _shown = _previewValue;
            Apply();
        };
#endif
    }
}
