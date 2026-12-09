using MagnetMayhem.Core;
using UnityEngine;

namespace MagnetMayhem.UI
{
    public abstract class UiView : MonoBehaviour, ITickable
    {
        protected UiRoot Ui { get; private set; }
        protected float Clock { get; private set; }

        public bool IsVisible => gameObject.activeSelf;

        protected void Attach(UiRoot ui)
        {
            Ui = ui;
            Ui.Resized += OnResized;
        }

        protected virtual void OnDestroy()
        {
            if (Ui != null) Ui.Resized -= OnResized;
        }

        private void OnResized()
        {
            if (IsVisible) Layout();
        }

        public virtual void Show()
        {
            gameObject.SetActive(true);
            Clock = 0f;
            Layout();
        }

        public virtual void Hide() => gameObject.SetActive(false);

        public void Tick(float deltaTime)
        {
            if (!IsVisible) return;
            Clock += deltaTime;
            OnTick(deltaTime);
        }

        protected virtual void Layout() { }

        protected virtual void OnTick(float deltaTime) { }
    }
}
