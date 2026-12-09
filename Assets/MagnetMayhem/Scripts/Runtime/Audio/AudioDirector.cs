using System;
using MagnetMayhem.Core;
using MagnetMayhem.Gameplay;

namespace MagnetMayhem.Audio
{
    public sealed class AudioDirector : IDisposable
    {
        private readonly IEventBus _events;
        private readonly ISfxPlayer _sfx;

        public AudioDirector(IEventBus events, ISfxPlayer sfx)
        {
            _events = events;
            _sfx = sfx;
            _events.Subscribe<MagnetToggled>(OnMagnet);
            _events.Subscribe<ItemCaught>(OnCaught);
            _events.Subscribe<HazardHit>(OnHazard);
            _events.Subscribe<PartBanked>(OnBanked);
            _events.Subscribe<ClumpReleased>(OnReleased);
            _events.Subscribe<AttemptFailed>(OnFailed);
            _events.Subscribe<UiClicked>(OnClick);
            _events.Subscribe<FinaleBeat>(OnFinale);
            _events.Subscribe<EndCardShown>(OnEndCard);
        }

        private void OnMagnet(MagnetToggled e)
        {
            _sfx.SetHum(e.On);
            if (e.On) _sfx.Play(SfxId.MagnetOn, 0.8f);
        }

        private void OnCaught(ItemCaught e) => _sfx.Play(SfxId.Clink, 0.6f, 0.15f);
        private void OnHazard(HazardHit e) => _sfx.Play(e.Kind == ItemKind.Bomb ? SfxId.Explosion : SfxId.Glass);
        private void OnBanked(PartBanked e) => _sfx.Play(SfxId.Crunch, 0.5f, 0.2f);

        private void OnReleased(ClumpReleased e)
        {
            if (e.OverCrusher) _sfx.Play(SfxId.Bank, 0.8f, 0f);
        }

        private void OnFailed(AttemptFailed e)
        {
            _sfx.SetHum(false);
            _sfx.Play(SfxId.Fail, 1f, 0f);
        }

        private void OnClick(UiClicked e) => _sfx.Play(SfxId.Click, 0.8f, 0f);

        private void OnFinale(FinaleBeat e)
        {
            switch (e.Kind)
            {
                case FinaleBeatKind.Rumble: _sfx.Play(SfxId.Crunch, 1f, 0f); break;
                case FinaleBeatKind.PartsBurst: _sfx.Play(SfxId.Whoosh, 1f, 0f); break;
                case FinaleBeatKind.PartSnap: _sfx.Play(SfxId.Snap, 0.5f, 0.2f); break;
                case FinaleBeatKind.PowerUp: _sfx.Play(SfxId.PowerUp, 1f, 0f); break;
                case FinaleBeatKind.MonsterHop: _sfx.Play(SfxId.Crunch, 0.4f, 0.3f); break;
                case FinaleBeatKind.MonsterRoar: _sfx.Play(SfxId.Roar, 1f, 0f); break;
                case FinaleBeatKind.Stomp: _sfx.Play(SfxId.Stomp, 1f, 0f); break;
                case FinaleBeatKind.Victory: _sfx.Play(SfxId.Win, 1f, 0f); break;
            }
        }

        private void OnEndCard(EndCardShown e) => _sfx.SetHum(false);

        public void Dispose()
        {
            _events.Unsubscribe<MagnetToggled>(OnMagnet);
            _events.Unsubscribe<ItemCaught>(OnCaught);
            _events.Unsubscribe<HazardHit>(OnHazard);
            _events.Unsubscribe<PartBanked>(OnBanked);
            _events.Unsubscribe<ClumpReleased>(OnReleased);
            _events.Unsubscribe<AttemptFailed>(OnFailed);
            _events.Unsubscribe<UiClicked>(OnClick);
            _events.Unsubscribe<FinaleBeat>(OnFinale);
            _events.Unsubscribe<EndCardShown>(OnEndCard);
        }
    }
}
