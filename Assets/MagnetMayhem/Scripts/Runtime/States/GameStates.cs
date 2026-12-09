using MagnetMayhem.Core;
using MagnetMayhem.Finale;
using MagnetMayhem.Gameplay;
using MagnetMayhem.Input;
using MagnetMayhem.Platform;
using MagnetMayhem.UI;

namespace MagnetMayhem.States
{
    public interface IGameFlow
    {
        void StartPlaying();
        void Retry();
        void Fail();
        void Win();
        void ShowEndCard(bool won);
    }

    public sealed class GameContext
    {
        public GameSession Session;
        public IGameplayInput Input;
        public IEventBus Events;
        public LaunchOptions Options;
        public IAdLifecycle Lifecycle;
        public IFinale Finale;
        public HudView Hud;
        public TutorialView Tutorial;
        public FailView FailView;
        public EndCardView EndCard;
    }

    // first touch starts the game and already grabs
    public sealed class TutorialState : IState
    {
        private readonly GameContext _ctx;
        private readonly IGameFlow _flow;

        public TutorialState(GameContext ctx, IGameFlow flow)
        {
            _ctx = ctx;
            _flow = flow;
        }

        public void Enter()
        {
            _ctx.Session.ResetRound();
            _ctx.Session.IsPlaying = false;
            _ctx.Tutorial.Show();
            _ctx.Hud.Show();
        }

        public void Tick(float deltaTime)
        {
            _ctx.Session.Tick(_ctx.Input, WorldTick.Spawn, deltaTime);
            if (_ctx.Input.Pressed) _flow.StartPlaying();
        }

        public void Exit() => _ctx.Tutorial.Hide();
    }

    public sealed class PlayingState : IState
    {
        private readonly GameContext _ctx;
        private readonly IGameFlow _flow;
        private bool _hasBanked;

        public PlayingState(GameContext ctx, IGameFlow flow)
        {
            _ctx = ctx;
            _flow = flow;
        }

        public void Enter()
        {
            _ctx.Session.IsPlaying = true;
            _ctx.Hud.Show();
            _hasBanked = false;
        }

        public void Tick(float deltaTime)
        {
            var session = _ctx.Session;
            session.Tick(_ctx.Input, WorldTick.Play, deltaTime);
            _hasBanked |= session.Banked > 0;
            session.ShowCrusherHint(!_hasBanked && session.ClumpCount >= 4);

            if (session.IsComplete) _flow.Win();
            else if (session.TimeUp) _flow.Fail();
        }

        public void Exit()
        {
            _ctx.Session.IsPlaying = false;
            _ctx.Session.ShowCrusherHint(false);
        }
    }

    public sealed class FailState : IState
    {
        private const float AutoRetryDelay = 2f;
        private const float NoRetryHold = 1.6f;
        private readonly GameContext _ctx;
        private readonly IGameFlow _flow;
        private bool _canRetry;
        private float _time;

        public FailState(GameContext ctx, IGameFlow flow)
        {
            _ctx = ctx;
            _flow = flow;
        }

        public void Begin(bool canRetry) => _canRetry = canRetry;

        public void Enter()
        {
            _time = 0f;
            _ctx.Session.ForceRelease();
            _ctx.FailView.Show(_canRetry);
            _ctx.Events.Publish(new AttemptFailed { CanRetry = _canRetry });
        }

        public void Tick(float deltaTime)
        {
            _time += deltaTime;
            _ctx.Session.Tick(_ctx.Input, WorldTick.Spawn, deltaTime);
            if (!_canRetry && _time > NoRetryHold) _flow.ShowEndCard(false);
            else if (_canRetry && _ctx.Options.Autoplay && _time > AutoRetryDelay) _flow.Retry();
        }

        public void Exit() => _ctx.FailView.Hide();
    }

    public sealed class FinaleState : IState
    {
        private readonly GameContext _ctx;
        private readonly IGameFlow _flow;

        public FinaleState(GameContext ctx, IGameFlow flow)
        {
            _ctx = ctx;
            _flow = flow;
        }

        public void Enter()
        {
            _ctx.Hud.Hide();
            _ctx.Session.ForceRelease();
            _ctx.Session.ClearBelt();
            _ctx.Finale.Play(() => _flow.ShowEndCard(true));
        }

        public void Tick(float deltaTime) => _ctx.Session.Tick(_ctx.Input, WorldTick.None, deltaTime);

        public void Exit() { }
    }

    public sealed class EndCardState : IState
    {
        private readonly GameContext _ctx;
        private bool _won;

        public EndCardState(GameContext ctx) => _ctx = ctx;

        public void Begin(bool won) => _won = won;

        public void Enter()
        {
            _ctx.Hud.Hide();
            _ctx.EndCard.Show(_won);
            _ctx.Events.Publish(new EndCardShown { Won = _won });
            _ctx.Lifecycle.GameEnded();
        }

        public void Tick(float deltaTime) => _ctx.Session.Tick(_ctx.Input, WorldTick.None, deltaTime);

        public void Exit() { }
    }

    public sealed class GameFlow : IGameFlow
    {
        private readonly StateMachine _machine;
        private readonly GameContext _ctx;
        private readonly TutorialState _tutorial;
        private readonly PlayingState _playing;
        private readonly FailState _fail;
        private readonly FinaleState _finale;
        private readonly EndCardState _endCard;
        private readonly int _maxAttempts;
        private int _attempt;

        public GameFlow(StateMachine machine, GameContext ctx, int retries)
        {
            _machine = machine;
            _ctx = ctx;
            _maxAttempts = 1 + retries;
            _tutorial = new TutorialState(ctx, this);
            _playing = new PlayingState(ctx, this);
            _fail = new FailState(ctx, this);
            _finale = new FinaleState(ctx, this);
            _endCard = new EndCardState(ctx);
        }

        public void Begin() => _machine.ChangeState(_tutorial);

        public void StartPlaying()
        {
            _attempt = 1;
            _ctx.Events.Publish(new AttemptStarted { Attempt = _attempt });
            _machine.ChangeState(_playing);
        }

        public void Retry()
        {
            _attempt++;
            _ctx.Session.ResetRound();
            _ctx.Events.Publish(new AttemptStarted { Attempt = _attempt });
            _machine.ChangeState(_playing);
        }

        public void Fail()
        {
            _fail.Begin(_attempt < _maxAttempts);
            _machine.ChangeState(_fail);
        }

        public void Win() => _machine.ChangeState(_finale);

        public void ShowEndCard(bool won)
        {
            if (_machine.Current == _endCard) return;
            _endCard.Begin(won);
            _machine.ChangeState(_endCard);
        }
    }
}
