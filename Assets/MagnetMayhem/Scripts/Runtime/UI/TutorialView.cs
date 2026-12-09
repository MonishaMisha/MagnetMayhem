using System;
using MagnetMayhem.Core;
using UnityEngine;

namespace MagnetMayhem.UI
{
    public sealed class TutorialView : UiView
    {
        [SerializeField] private SpriteRenderer _hand;
        [SerializeField] private SpriteRenderer _ring;
        [Tooltip("Pulsed every frame; its parent carries the screen anchor.")]
        [SerializeField] private Transform _headline;
        [Tooltip("Offset of the hand sprite from the pointed position.")]
        [SerializeField] private Vector2 _handOffset = new Vector2(0.1f, -0.1f);
        [SerializeField, Min(0.5f)] private float _loopSeconds = 2.6f;

        private Func<Vector2> _grabPoint;
        private Func<Vector2> _dropPoint;

        public void Init(UiRoot ui, Func<Vector2> grabPoint, Func<Vector2> dropPoint)
        {
            Attach(ui);
            _grabPoint = grabPoint;
            _dropPoint = dropPoint;
        }

        protected override void OnTick(float deltaTime)
        {
            // Timeline (fractions of the default 2.6 s loop): fade in, hold, drag, release.
            var t = Mathf.Repeat(Clock, _loopSeconds) * (2.6f / _loopSeconds);
            var grab = _grabPoint();
            var drop = _dropPoint();
            Vector2 position;
            float press;
            var alpha = 1f;
            if (t < 0.35f)
            {
                position = grab + Vector2.down * (0.5f * (1f - t / 0.35f));
                press = 0f;
                alpha = t / 0.35f;
            }
            else if (t < 1.3f)
            {
                position = grab;
                press = 1f;
            }
            else if (t < 2.1f)
            {
                position = Vector2.Lerp(grab, drop, Ease.InOutQuad((t - 1.3f) / 0.8f));
                press = 1f;
            }
            else
            {
                position = drop;
                press = 1f - (t - 2.1f) / 0.5f;
                alpha = 1f - (t - 2.1f) / 0.5f;
            }

            _hand.transform.localPosition = position + _handOffset;
            _hand.transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.85f, press);
            _hand.color = new Color(1f, 1f, 1f, alpha);

            var ring = Mathf.Repeat(Clock * 1.8f, 1f);
            _ring.transform.localPosition = position;
            _ring.transform.localScale = Vector3.one * ((0.3f + ring * 0.9f) * press);
            _ring.color = new Color(1f, 1f, 1f, (1f - ring) * 0.6f * press);

            _headline.localScale = Vector3.one * (1f + Mathf.Sin(Clock * 5f) * 0.04f);
        }
    }
}
