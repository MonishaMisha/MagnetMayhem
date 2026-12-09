using System;
using System.Collections.Generic;
using MagnetMayhem.Core;
using UnityEngine;

namespace MagnetMayhem.Input
{
    public interface IUiHitTarget
    {
        bool IsInteractable { get; }
        int Priority { get; }
        bool Contains(Vector2 uiPoint);
        void Click();
    }

    // pointer minus any touches that landed on UI
    public interface IGameplayInput
    {
        bool Held { get; }
        bool Pressed { get; }
        bool Released { get; }
        Vector2 ScreenPosition { get; }
    }

    public sealed class InputRouter : IGameplayInput, ITickable
    {
        private readonly IPointerInput _pointer;
        private readonly Func<Vector2, Vector2> _screenToUi;
        private readonly List<IUiHitTarget> _targets = new List<IUiHitTarget>();
        private bool _capturedByUi;

        public bool Held { get; private set; }
        public bool Pressed { get; private set; }
        public bool Released { get; private set; }
        public Vector2 ScreenPosition { get; private set; }

        public InputRouter(IPointerInput pointer, Func<Vector2, Vector2> screenToUi)
        {
            _pointer = pointer;
            _screenToUi = screenToUi;
        }

        public void Register(IUiHitTarget target)
        {
            _targets.Add(target);
            _targets.Sort((a, b) => b.Priority.CompareTo(a.Priority));
        }

        public void Tick(float deltaTime)
        {
            _pointer.Tick(deltaTime);
            Pressed = false;
            Released = false;

            if (_pointer.Pressed)
            {
                var hit = FindTarget(_screenToUi(_pointer.Position));
                if (hit != null)
                {
                    _capturedByUi = true;
                    Held = false;
                    hit.Click();
                }
                else
                {
                    _capturedByUi = false;
                    Pressed = true;
                }
            }

            if (_capturedByUi)
            {
                if (!_pointer.IsDown) _capturedByUi = false;
                return;
            }

            var wasHeld = Held;
            Held = _pointer.IsDown;
            Released = wasHeld && !Held;
            if (Held || Pressed) ScreenPosition = _pointer.Position;
        }

        private IUiHitTarget FindTarget(Vector2 uiPoint)
        {
            foreach (var target in _targets)
                if (target.IsInteractable && target.Contains(uiPoint)) return target;
            return null;
        }
    }
}
