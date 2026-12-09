using MagnetMayhem.Core;
using MagnetMayhem.Gameplay;
using MagnetMayhem.Rendering;
using UnityEngine;

namespace MagnetMayhem.UI
{
    public sealed class HudView : UiView
    {
        [Header("Progress")]
        [SerializeField] private Transform _barGroup;
        [SerializeField] private UiProgressBar _bar;
        [SerializeField] private Label _title;
        [SerializeField] private Label _count;
        [Tooltip("The bar never gets wider than this.")]
        [SerializeField, Min(1f)] private float _maxBarWidth = 4.8f;
        [Tooltip("Free space kept on each side of the bar on narrow screens.")]
        [SerializeField, Min(0f)] private float _sideMargin = 0.4f;
        [Tooltip("Inset of the title / count labels from the bar ends.")]
        [SerializeField] private float _labelInset = 0.05f;
        [SerializeField, Min(0f)] private float _bankBump = 0.05f;

        [Header("Timer")]
        [SerializeField] private Transform _timePill;
        [SerializeField] private Label _time;
        [SerializeField, Min(0)] private int _urgentSeconds = 5;
        [SerializeField] private Color _urgentColor = new Color32(232, 64, 64, 255);

        private IRoundStatus _status;
        private IEventBus _events;
        private Color _timeColor;
        private int _shownBanked = -1;
        private int _shownSeconds = -1;
        private float _bump;

        public void Init(UiRoot ui, IRoundStatus status, IEventBus events)
        {
            Attach(ui);
            _status = status;
            _events = events;
            _timeColor = _time.Color;
            _events.Subscribe<PartBanked>(OnPartBanked);
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            _events?.Unsubscribe<PartBanked>(OnPartBanked);
        }

        private void OnPartBanked(PartBanked _) => _bump = 1f;

        public override void Show()
        {
            base.Show();
            _bar.SetValue(_status.Progress, 0f, true);
        }

        protected override void Layout()
        {
            var width = Mathf.Min(_maxBarWidth, Ui.HalfWidth * 2f - _sideMargin * 2f);
            _bar.SetWidth(width);
            var edge = width * 0.5f - _labelInset;
            SetX(_title.transform, -edge);
            SetX(_count.transform, edge);
        }

        private static void SetX(Transform t, float x)
        {
            var p = t.localPosition;
            t.localPosition = new Vector3(x, p.y, p.z);
        }

        protected override void OnTick(float deltaTime)
        {
            _bar.SetValue(_status.Progress, deltaTime);
            if (_status.Banked != _shownBanked)
            {
                _shownBanked = _status.Banked;
                _count.Text = Mathf.Min(_status.Banked, _status.Target) + "/" + _status.Target;
            }

            _bump = Mathf.Max(0f, _bump - deltaTime * 5f);
            _barGroup.localScale = Vector3.one * (1f + _bump * _bankBump);

            var remaining = Mathf.CeilToInt(_status.TimeRemaining);
            if (remaining != _shownSeconds)
            {
                _shownSeconds = remaining;
                _time.Text = "0:" + remaining.ToString("00");
            }

            var urgent = remaining <= _urgentSeconds;
            _time.Color = urgent && Mathf.Repeat(Clock, 0.5f) < 0.25f ? _urgentColor : _timeColor;
            _timePill.localScale = Vector3.one * (urgent ? 1f + Mathf.Sin(Clock * 12f) * 0.05f : 1f);
        }
    }
}
