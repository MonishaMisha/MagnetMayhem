using System;
using MagnetMayhem.Core;
using UnityEngine;

namespace MagnetMayhem.UI
{
    // UI space: the screen is always 10 units tall, width follows the aspect ratio.
    [DisallowMultipleComponent]
    public sealed class UiRoot : MonoBehaviour, ITickable
    {
        public const int Layer = 5; // built-in "UI" layer
        private const float HalfHeightUnits = 5f;

        [SerializeField] private Camera _camera;

        [Header("Screens")]
        [SerializeField] private InstallButtonView _install;
        [SerializeField] private HudView _hud;
        [SerializeField] private TutorialView _tutorial;
        [SerializeField] private FailView _fail;
        [SerializeField] private EndCardView _endCard;

        private UiAnchor[] _anchors;
        private int _width, _height;

        public Camera Camera => _camera;
        public InstallButtonView Install => _install;
        public HudView Hud => _hud;
        public TutorialView Tutorial => _tutorial;
        public FailView Fail => _fail;
        public EndCardView EndCard => _endCard;
        public float HalfWidth { get; private set; }
        public float HalfHeight => HalfHeightUnits;

        public event Action Resized;

        private void Awake()
        {
            _anchors = GetComponentsInChildren<UiAnchor>(true);
            Refresh();
        }

        public Vector2 ScreenToUi(Vector2 screen)
        {
            var p = _camera.ScreenToWorldPoint(new Vector3(screen.x, screen.y, 10f));
            return new Vector2(p.x, p.y);
        }

        public Vector2 FromWorld(Camera worldCamera, Vector3 world) =>
            ScreenToUi(worldCamera.WorldToScreenPoint(world));

        public void Tick(float deltaTime)
        {
            if (Screen.width != _width || Screen.height != _height) Refresh();
        }

        private void Refresh()
        {
            _width = Screen.width;
            _height = Screen.height;
            HalfWidth = HalfHeightUnits * Mathf.Max(0.1f, _camera.aspect);
            foreach (var anchor in _anchors) anchor.Apply(this);
            Resized?.Invoke();
        }

        // anchor is -1..1 on each axis
        public Vector3 Anchor(float ax, float ay, float ox, float oy) =>
            new Vector3(ax * HalfWidth + ox, ay * HalfHeight + oy, 0f);
    }
}
