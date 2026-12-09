using System;
using MagnetMayhem.Core;
using UnityEngine;

namespace MagnetMayhem.UI
{
    public sealed class InstallButtonView : UiView
    {
        [SerializeField] private UiButton _button;

        public UiButton Button => _button;

        public void Init(UiRoot ui, IEventBus events, Action onClick)
        {
            Attach(ui);
            _button.Bind(onClick, events);
        }

        protected override void OnTick(float deltaTime) => _button.Tick(deltaTime, Clock);
    }
}
