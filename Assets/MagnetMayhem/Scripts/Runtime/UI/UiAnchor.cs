using UnityEngine;

namespace MagnetMayhem.UI
{
    // Re-applied by UiRoot whenever the screen size changes.
    [DisallowMultipleComponent]
    public sealed class UiAnchor : MonoBehaviour
    {
        [Tooltip("-1..1 on each axis: (-1,-1) bottom-left, (0,0) centre, (1,1) top-right.")]
        [SerializeField] private Vector2 _anchor;
        [Tooltip("Offset from the anchor, in UI units (the screen is 10 units tall).")]
        [SerializeField] private Vector2 _offset;
        [Tooltip("Content width in UI units. When the screen is narrower, the transform is scaled down to fit. 0 = never scale.")]
        [SerializeField, Min(0f)] private float _fitWidth;

        public void Apply(UiRoot ui)
        {
            transform.localPosition = ui.Anchor(_anchor.x, _anchor.y, _offset.x, _offset.y);
            if (_fitWidth > 0f) transform.localScale = Vector3.one * Mathf.Min(1f, ui.HalfWidth * 2f / _fitWidth);
        }
    }
}
