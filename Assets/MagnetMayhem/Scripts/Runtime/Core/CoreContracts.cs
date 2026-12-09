using System.Collections;
using UnityEngine;

namespace MagnetMayhem.Core
{
    // Ticked by GameBootstrap rather than Update so the frame order is explicit.
    public interface ITickable
    {
        void Tick(float deltaTime);
    }

    public interface ICoroutineRunner
    {
        Coroutine Run(IEnumerator routine);
        void Stop(Coroutine routine);
    }

    public interface IState
    {
        void Enter();
        void Tick(float deltaTime);
        void Exit();
    }

    public sealed class StateMachine : ITickable
    {
        public IState Current { get; private set; }

        public void ChangeState(IState next)
        {
            Current?.Exit();
            Current = next;
            Current?.Enter();
        }

        public void Tick(float deltaTime) => Current?.Tick(deltaTime);
    }
}
