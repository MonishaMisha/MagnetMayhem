using System;
using MagnetMayhem.Core;
using MagnetMayhem.Rendering;
using UnityEngine;

namespace MagnetMayhem.UI
{
    public sealed class FailView : UiView
    {
        [SerializeField] private SpriteRenderer _dim;
        [SerializeField] private Transform _panel;
        [SerializeField] private Transform _title;
        [SerializeField] private Label _subtitle;
        [SerializeField] private UiButton _retry;

        [Header("Copy")]
        [SerializeField] private string _retrySubtitle = "THE ROBOT NEEDS MORE PARTS";
        [SerializeField] private string _finalSubtitle = "SO CLOSE!";

        [Header("Animation")]
        [SerializeField, Min(0.01f)] private float _dimFade = 0.25f;
        [SerializeField, Min(0.01f)] private float _popDuration = 0.35f;

        private Color _dimColor;

        public UiButton RetryButton => _retry;

        public void Init(UiRoot ui, IEventBus events, Action onRetry)
        {
            Attach(ui);
            _dimColor = _dim.color;
            _retry.Bind(onRetry, events);
            Hide();
        }

        public void Show(bool canRetry)
        {
            _retry.Visible = canRetry;
            _subtitle.Text = canRetry ? _retrySubtitle : _finalSubtitle;
            Show();
        }

        protected override void OnTick(float deltaTime)
        {
            var appear = Ease.OutBack(Mathf.Clamp01(Clock / _popDuration));
            var dim = _dimColor;
            dim.a *= Mathf.Clamp01(Clock / _dimFade);
            _dim.color = dim;
            _panel.localScale = Vector3.one * appear;
            _title.localScale = Vector3.one * appear;
            _retry.Tick(deltaTime, Clock);
        }
    }
}
