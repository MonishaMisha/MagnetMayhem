using System;
using UnityEngine;

namespace MagnetMayhem.Platform
{
    // read from the page url, e.g. index.html?autoplay=1
    public sealed class LaunchOptions
    {
        public bool Autoplay { get; }

        public LaunchOptions(bool autoplay) => Autoplay = autoplay;

        public static LaunchOptions FromEnvironment(bool editorAutoplay)
        {
            var autoplay = Application.isEditor && editorAutoplay;
            autoplay |= HasFlag(Application.absoluteURL, "autoplay");
            return new LaunchOptions(autoplay);
        }

        private static bool HasFlag(string url, string key)
        {
            if (string.IsNullOrEmpty(url)) return false;
            var query = url.IndexOf('?');
            if (query < 0) return false;
            var parts = url.Substring(query + 1).Split('&', '#');
            foreach (var part in parts)
            {
                var eq = part.IndexOf('=');
                var name = eq < 0 ? part : part.Substring(0, eq);
                if (!string.Equals(name, key, StringComparison.OrdinalIgnoreCase)) continue;
                var value = eq < 0 ? "1" : part.Substring(eq + 1);
                return value == "1" || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);
            }

            return false;
        }
    }

    public sealed class PauseController : IDisposable
    {
        private readonly IVisibilitySource _source;

        public bool IsPaused { get; private set; }

        public PauseController(IVisibilitySource source)
        {
            _source = source;
            _source.VisibilityChanged += OnVisibilityChanged;
        }

        private void OnVisibilityChanged(bool visible)
        {
            IsPaused = !visible;
            Time.timeScale = visible ? 1f : 0f;
            AudioListener.pause = !visible;
        }

        public void Dispose() => _source.VisibilityChanged -= OnVisibilityChanged;
    }
}
