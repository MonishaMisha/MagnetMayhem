#if UNITY_WEBGL && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using AOT;
using MagnetMayhem.Config;

namespace MagnetMayhem.Platform
{
    // see Plugins/WebGL/MagnetMayhemBridge.jslib
    public sealed class WebGLAdPlatform : IStoreLauncher, IVisibilitySource, IAdLifecycle
    {
        private delegate void IntCallback(int value);

        [DllImport("__Internal")] private static extern void MM_Init(IntCallback onVisibility);
        [DllImport("__Internal")] private static extern void MM_OpenStore(string iosUrl, string androidUrl);
        [DllImport("__Internal")] private static extern void MM_GameReady();
        [DllImport("__Internal")] private static extern void MM_GameEnd();

        private static WebGLAdPlatform s_instance;
        private readonly StoreSettings _store;

        public event Action<bool> VisibilityChanged;

        public WebGLAdPlatform(StoreSettings store)
        {
            _store = store;
            s_instance = this;
            MM_Init(OnVisibility);
        }

        public void OpenStore() => MM_OpenStore(_store.IosUrl, _store.AndroidUrl);
        public void GameReady() => MM_GameReady();
        public void GameEnded() => MM_GameEnd();

        [MonoPInvokeCallback(typeof(IntCallback))]
        private static void OnVisibility(int visible) => s_instance?.VisibilityChanged?.Invoke(visible != 0);
    }
}
#endif
