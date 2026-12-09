using System;
using MagnetMayhem.Core;
using MagnetMayhem.Rendering;
using UnityEngine;

namespace MagnetMayhem.UI
{
    public sealed class EndCardView : UiView
    {
        [SerializeField] private SpriteRenderer _dim;
        [SerializeField] private Transform _glow;
        [SerializeField] private Transform _badge;
        [SerializeField] private Transform _titleTop;
        [SerializeField] private Transform _titleBottom;
        [SerializeField] private Label _subtitle;
        [SerializeField] private UiButton _play;

        [Header("Copy")]
        [SerializeField] private string _wonSubtitle = "ROBOT ASSEMBLED!";
        [SerializeField] private string _lostSubtitle = "SO CLOSE! CAN YOU BUILD IT?";

        [Header("Animation")]
        [SerializeField, Min(0.01f)] private float _dimFade = 0.3f;
        [SerializeField, Min(0.01f)] private float _popDuration = 0.45f;
        [SerializeField, Min(0f)] private float _titleStagger = 0.1f;
        [SerializeField, Min(0f)] private float _playButtonDelay = 0.35f;
        [SerializeField] private float _badgeSpin = 40f;
        [SerializeField] private float _glowSpin = -20f;

        private Color _dimColor;
        private Vector3 _badgeScale;

        public UiButton PlayButton => _play;

        public void Init(UiRoot ui, IEventBus events, Action onPlay)
        {
            Attach(ui);
            _dimColor = _dim.color;
            _badgeScale = _badge.localScale;
            _play.Bind(onPlay, events);
            Hide();
        }

        public void Show(bool won)
        {
            _subtitle.Text = won ? _wonSubtitle : _lostSubtitle;
            Show();
        }

        protected override void OnTick(float deltaTime)
        {
            var dim = _dimColor;
            dim.a *= Mathf.Clamp01(Clock / _dimFade);
            _dim.color = dim;

            var appear = Ease.OutBack(Mathf.Clamp01(Clock / _popDuration));
            _titleTop.localScale = Vector3.one * appear;
            _titleBottom.localScale = Vector3.one * Ease.OutBack(Mathf.Clamp01((Clock - _titleStagger) / _popDuration));
            _badge.localScale = _badgeScale * appear;
            _badge.localRotation = Quaternion.Euler(0f, 0f, Clock * _badgeSpin);
            _glow.localRotation = Quaternion.Euler(0f, 0f, Clock * _glowSpin);
            _play.Visible = Clock > _playButtonDelay;
            _play.Tick(deltaTime, Clock);
        }
    }
}
