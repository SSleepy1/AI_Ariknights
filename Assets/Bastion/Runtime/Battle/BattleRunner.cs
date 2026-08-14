using System;
using Bastion.Core.Time;
using UnityEngine;

namespace Bastion.Runtime.Battle
{
    public sealed class BattleRunner : MonoBehaviour
    {
        private BattleClock _clock;
        private bool _initialized;
        private bool _faulted;
        private bool _discardNextUpdateDelta;
        private long _publishedTick;

        public event Action<long, double> Tick;

        public long CurrentTick => _publishedTick;
        public bool IsFaulted => _faulted;
        public bool IsInitialized => _initialized;
        public bool IsPaused
        {
            get
            {
                EnsureInitialized();
                return _clock.IsPaused;
            }
        }

        public BattleTimeScale CurrentScale
        {
            get
            {
                EnsureInitialized();
                return _clock.Scale;
            }
        }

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

        public void ResetForNewBattle()
        {
            EnsureInitialized();
            if (_faulted)
                throw new InvalidOperationException("A faulted BattleRunner cannot start a new battle.");

            _clock.Reset();
            _publishedTick = 0;
            _discardNextUpdateDelta = true;
        }

        private void Update()
        {
            if (!_initialized || _faulted || _clock.IsPaused)
                return;

            if (_discardNextUpdateDelta)
            {
                _discardNextUpdateDelta = false;
                return;
            }

            int ticks = _clock.Advance(UnityEngine.Time.unscaledDeltaTime);
            long firstTick = _clock.Tick - ticks + 1;
            for (int index = 0; index < ticks; index++)
            {
                try
                {
                    Tick?.Invoke(firstTick + index, _clock.TickDuration);
                    _publishedTick = firstTick + index;
                }
                catch (Exception exception)
                {
                    _faulted = true;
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
