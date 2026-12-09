using UnityEngine;

namespace MagnetMayhem.Rendering
{
    // TextMesh label with an optional drop shadow.
    // The built-in font atlas is dynamic, so it's pushed through a property block instead of being
    // written into MM_Text. That also makes the text show up in prefab mode.
    [ExecuteAlways]
    [DisallowMultipleComponent]
    public sealed class Label : MonoBehaviour
    {
        private const string WarmupCharacters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!?%+-:./' ";
        private static readonly int MainTexId = Shader.PropertyToID("_MainTex");
        private static bool _atlasWarmed;

        [SerializeField] private TextMesh _main;
        [Tooltip("Optional. Its alpha follows the main text.")]
        [SerializeField] private TextMesh _shadow;
        [SerializeField, Range(0f, 1f)] private float _shadowAlpha = 0.45f;

        private MaterialPropertyBlock _block;

        public string Text
        {
            get => _main.text;
            set
            {
                if (_main.text == value) return;
                _main.text = value;
                if (_shadow != null) _shadow.text = value;
            }
        }

        public Color Color
        {
            get => _main.color;
            set
            {
                _main.color = value;
                if (_shadow != null) _shadow.color = new Color(0f, 0f, 0f, _shadowAlpha * value.a);
            }
        }

        public float Alpha
        {
            set
            {
                var c = _main.color;
                c.a = value;
                Color = c;
            }
        }

        private void OnEnable()
        {
            if (_main == null) return;
            if (Application.isPlaying && !_atlasWarmed && _main.font != null)
            {
                _main.font.RequestCharactersInTexture(WarmupCharacters, _main.fontSize, _main.fontStyle);
                _atlasWarmed = true;
            }

            BindAtlas();
            Font.textureRebuilt += OnFontTextureRebuilt;
        }

        private void OnDisable() => Font.textureRebuilt -= OnFontTextureRebuilt;

        private void OnFontTextureRebuilt(Font font)
        {
            if (_main != null && font == _main.font) BindAtlas();
        }

        private void BindAtlas()
        {
            var font = _main.font;
            var atlas = font != null && font.material != null ? font.material.mainTexture : null;
            if (atlas == null) return;
            _block ??= new MaterialPropertyBlock();
            _block.SetTexture(MainTexId, atlas);
            Apply(_main);
            Apply(_shadow);
        }

        private void Apply(TextMesh mesh)
        {
            if (mesh != null && mesh.TryGetComponent<MeshRenderer>(out var r)) r.SetPropertyBlock(_block);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (_main == null || _shadow == null) return;
            _shadow.text = _main.text;
            _shadow.font = _main.font;
            _shadow.fontSize = _main.fontSize;
            _shadow.fontStyle = _main.fontStyle;
            _shadow.characterSize = _main.characterSize;
            _shadow.anchor = _main.anchor;
            _shadow.alignment = _main.alignment;
        }
#endif
    }
}
