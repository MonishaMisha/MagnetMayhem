using System;
using System.Collections.Generic;
using MagnetMayhem.Config;
using MagnetMayhem.Input;
using MagnetMayhem.World;
using UnityEngine;

namespace MagnetMayhem.Gameplay
{
    [Flags]
    public enum WorldTick
    {
        None = 0,
        Spawn = 1,
        Controls = 2,
        Timer = 4,
        Play = Spawn | Controls | Timer
    }

    public struct BeltItemInfo
    {
        public float X;
        public bool IsHazard;
    }

    public interface IAutoplayWorldView
    {
        bool IsPlaying { get; }
        float MagnetX { get; }
        float MagnetRange { get; }
        float CrusherX { get; }
        int ClumpCount { get; }
        float TimeRemaining { get; }
        void CollectBeltItems(List<BeltItemInfo> into);
    }

    public interface IRoundStatus
    {
        float Progress { get; }
        float TimeRemaining { get; }
        float Duration { get; }
        int ClumpCount { get; }
        int Banked { get; }
        int Target { get; }
    }

    public sealed class GameSession : IAutoplayWorldView, IRoundStatus
    {
        private readonly WorldLayout _layout;
        private readonly ItemWorld _items;
        private readonly Spawner _spawner;
        private readonly ItemMotionSystem _motion;
        private readonly MagnetAttractor _attractor;
        private readonly MagnetController _controller;
        private readonly Clump _clump;
        private readonly Crane _crane;
        private readonly ConveyorBelt _belt;
        private readonly Crusher _crusher;
        private readonly ProgressTracker _progress;
        private readonly AttemptTimer _timer;

        public GameSession(WorldLayout layout, ItemWorld items, Spawner spawner, ItemMotionSystem motion,
            MagnetAttractor attractor, MagnetController controller, Clump clump, Crane crane, ConveyorBelt belt,
            Crusher crusher, ProgressTracker progress, AttemptTimer timer)
        {
            _layout = layout;
            _items = items;
            _spawner = spawner;
            _motion = motion;
            _attractor = attractor;
            _controller = controller;
            _clump = clump;
            _crane = crane;
            _belt = belt;
            _crusher = crusher;
            _progress = progress;
            _timer = timer;
        }

        public bool IsPlaying { get; set; }
        public bool IsComplete => _progress.IsComplete;
        public bool TimeUp => _timer.Expired;
        public int Banked => _progress.Banked;
        public int Target => _progress.Target;
        public float Progress => _progress.Normalized;
        public float TimeRemaining => _timer.Remaining;
        public float Duration => _timer.Duration;
        public int ClumpCount => _clump.Count;
        public float MagnetX => _crane.X;
        public float MagnetRange => _attractor.EffectiveRange;
        public float CrusherX => _layout.CrusherX;

        public void ResetRound()
        {
            _controller.Release();
            _items.DespawnAll();
            _progress.Reset();
            _timer.Reset();
            _spawner.Reset();
            _crane.ResetPosition(-1.2f);
            _spawner.Prefill(_belt.Speed);
        }

        public void Tick(IGameplayInput input, WorldTick mode, float deltaTime)
        {
            if ((mode & WorldTick.Timer) != 0) _timer.Tick(deltaTime);
            if ((mode & WorldTick.Spawn) != 0) _spawner.Tick(deltaTime);
            if ((mode & WorldTick.Controls) != 0) _controller.Tick(input, deltaTime);
            else _crane.Idle(deltaTime);

            _attractor.Tick(deltaTime);
            _motion.Tick(deltaTime);
            _clump.Tick(deltaTime);
            _belt.Tick(deltaTime);
            _crane.Tick(deltaTime);
            _crusher.Tick(deltaTime);
        }

        public void ForceRelease() => _controller.Release();

        public void ShowCrusherHint(bool visible) => _crusher.HintVisible = visible;

        public void CollectBeltItems(List<BeltItemInfo> into)
        {
            into.Clear();
            foreach (var item in _items.Active)
                if (item.State == ItemState.OnBelt)
                    into.Add(new BeltItemInfo { X = item.Position.x, IsHazard = item.Definition.IsHazard });
        }

        // used right before the finale
        public void ClearBelt()
        {
            foreach (var item in _items.Active)
            {
                if (item.State == ItemState.Attached) continue;
                item.State = ItemState.Sinking;
                item.Timer = 0f;
                item.Velocity = new Vector3(0f, 1.5f, 0f);
                item.Spin = UnityEngine.Random.insideUnitSphere * 300f;
            }
        }
    }
}
