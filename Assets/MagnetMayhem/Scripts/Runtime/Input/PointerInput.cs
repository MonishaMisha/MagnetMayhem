using UnityEngine;

namespace MagnetMayhem.Input
{
    public interface IPointerInput
    {
        bool IsDown { get; }
        bool Pressed { get; }
        bool Released { get; }
        Vector2 Position { get; }
        void Tick(float deltaTime);
    }

    public sealed class LegacyPointerInput : IPointerInput
    {
        private bool _wasDown;

        public bool IsDown { get; private set; }
        public bool Pressed { get; private set; }
        public bool Released { get; private set; }
        public Vector2 Position { get; private set; }

        public void Tick(float deltaTime)
        {
            bool down;
            Vector2 position;
            if (UnityEngine.Input.touchCount > 0)
            {
                var touch = UnityEngine.Input.GetTouch(0);
                down = touch.phase != TouchPhase.Ended && touch.phase != TouchPhase.Canceled;
                position = touch.position;
            }
            else
            {
                down = UnityEngine.Input.GetMouseButton(0);
                position = UnityEngine.Input.mousePosition;
            }

            Pressed = (down && !_wasDown) || UnityEngine.Input.GetMouseButtonDown(0);
            Released = (!down && _wasDown) || (UnityEngine.Input.GetMouseButtonUp(0) && !down);
            IsDown = down;
            if (down || Pressed) Position = position;
            _wasDown = down;
        }
    }

    // Bot plays until the first real touch, then the player keeps control.
    public sealed class TakeoverPointerInput : IPointerInput
    {
        private readonly IPointerInput _human;
        private readonly IPointerInput _bot;
        private bool _humanActive;

        public TakeoverPointerInput(IPointerInput human, IPointerInput bot)
        {
            _human = human;
            _bot = bot;
        }

        private IPointerInput Active => _humanActive ? _human : _bot;

        public bool IsDown => Active.IsDown;
        public bool Pressed => Active.Pressed;
        public bool Released => Active.Released;
        public Vector2 Position => Active.Position;

        public void Tick(float deltaTime)
        {
            _human.Tick(deltaTime);
            if (!_humanActive && _human.Pressed) _humanActive = true;
            if (!_humanActive) _bot.Tick(deltaTime);
        }
    }
}
