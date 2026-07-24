using System;
using Bastion.Core.Time;
using UnityEngine;

namespace Bastion.Runtime.Battle
{
    public sealed class BattleRunner : MonoBehaviour
    {
        private BattleClock _clock;
        private bool _initialized;

        public event Action<long, double> Tick;

        public long CurrentTick => _clock?.Tick ?? 0;

        public void Initialize(int ticksPerSecond = 30)
        {
            if (_initialized)
                throw new InvalidOperationException("BattleRunner is already initialized.");

            _clock = new BattleClock(ticksPerSecond);
            _initialized = true;
        }

        public void SetPaused(bool paused)
        {
            EnsureInitialized();
            _clock.SetPaused(paused);
        }

        public void SetScale(BattleTimeScale scale)
        {
            EnsureInitialized();
            _clock.SetScale(scale);
        }

        private void Update()
        {
            if (!_initialized || _clock.IsPaused)
                return;

            int ticks = _clock.Advance(UnityEngine.Time.unscaledDeltaTime);
            long firstTick = _clock.Tick - ticks + 1;
            for (int index = 0; index < ticks; index++)
            {
                try
                {
                    Tick?.Invoke(firstTick + index, _clock.TickDuration);
                }
                catch (Exception exception)
                {
                    Debug.LogException(exception, this);
                    enabled = false;
                    return;
                }
            }
        }

        private void EnsureInitialized()
        {
            if (!_initialized)
                throw new InvalidOperationException("BattleRunner is not initialized.");
        }
    }
}
