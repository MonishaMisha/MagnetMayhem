using System;
using MagnetMayhem.Config;
using UnityEngine;

namespace MagnetMayhem.Platform
{
    public interface IStoreLauncher
    {
        void OpenStore();
    }

    // tab switch, MRAID not viewable, etc.
    public interface IVisibilitySource
    {
        event Action<bool> VisibilityChanged;
    }

    // some networks want game ready / game end pings
    public interface IAdLifecycle
    {
        void GameReady();
        void GameEnded();
    }

    public static class AdPlatformFactory
    {
        public static void Create(StoreSettings store, out IStoreLauncher launcher, out IVisibilitySource visibility,
            out IAdLifecycle lifecycle)
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            var platform = new WebGLAdPlatform(store);
#else
            var platform = new EditorAdPlatform(store);
#endif
            launcher = platform;
            visibility = platform;
            lifecycle = platform;
        }
    }

    // Editor stand-in. Press V in play mode to fake the ad being hidden.
    public sealed class EditorAdPlatform : IStoreLauncher, IVisibilitySource, IAdLifecycle
    {
        private readonly StoreSettings _store;
        public event Action<bool> VisibilityChanged;

        public EditorAdPlatform(StoreSettings store) => _store = store;

        public void OpenStore()
        {
            var url = Application.platform == RuntimePlatform.IPhonePlayer ? _store.IosUrl : _store.AndroidUrl;
            Debug.Log("[MagnetMayhem] Store link: " + url);
        }

        public void GameReady() => Debug.Log("[MagnetMayhem] gameReady");
        public void GameEnded() => Debug.Log("[MagnetMayhem] gameEnd");

        public void SimulateVisibility(bool visible) => VisibilityChanged?.Invoke(visible);
    }
}
