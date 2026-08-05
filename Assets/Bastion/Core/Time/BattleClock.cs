using System;

namespace Bastion.Core.Time
{
    public sealed class BattleClock
    {
        private readonly int _maxTicksPerAdvance;
        private double _accumulator;
        private double _scaleMultiplier = 1.0;
        private bool _paused;

        public BattleClock(int ticksPerSecond, int maxTicksPerAdvance = 8)
        {
            if (ticksPerSecond <= 0)
                throw new ArgumentOutOfRangeException(nameof(ticksPerSecond));
            if (maxTicksPerAdvance <= 0)
                throw new ArgumentOutOfRangeException(nameof(maxTicksPerAdvance));

            TickDuration = 1.0 / ticksPerSecond;
            _maxTicksPerAdvance = maxTicksPerAdvance;
        }

        public long Tick { get; private set; }
        public double TickDuration { get; }
        public double PendingSeconds => _accumulator;
        public bool IsPaused => _paused;
        public BattleTimeScale Scale { get; private set; } = BattleTimeScale.Normal;

        public void SetPaused(bool paused)
        {
            _paused = paused;
            if (paused)
                _accumulator = 0.0;
        }

        public void SetScale(BattleTimeScale scale)
        {
            _scaleMultiplier = scale switch
            {
                BattleTimeScale.Tactical => 0.5,
                BattleTimeScale.Normal => 1.0,
                BattleTimeScale.Fast => 2.0,
                _ => throw new ArgumentOutOfRangeException(nameof(scale), scale, null)
            };
            Scale = scale;
        }

        public void Reset()
        {
            Tick = 0;
            _accumulator = 0.0;
            _paused = false;
            SetScale(BattleTimeScale.Normal);
        }

        public int Advance(double realDeltaSeconds)
        {
            if (double.IsNaN(realDeltaSeconds) || double.IsInfinity(realDeltaSeconds) || realDeltaSeconds < 0.0)
                throw new ArgumentOutOfRangeException(nameof(realDeltaSeconds));
            if (_paused || realDeltaSeconds == 0.0)
                return 0;

            _accumulator += realDeltaSeconds * _scaleMultiplier;
            double overflowThreshold = TickDuration * (_maxTicksPerAdvance + 1.0);
            if (double.IsInfinity(_accumulator) || _accumulator >= overflowThreshold)
            {
                _accumulator = 0.0;
                Tick += _maxTicksPerAdvance;
                return _maxTicksPerAdvance;
            }

            double tickProgress = _accumulator / TickDuration;
            int availableTicks = (int)System.Math.Floor(tickProgress);
            int ticks = System.Math.Min(availableTicks, _maxTicksPerAdvance);
            _accumulator = (tickProgress - ticks) * TickDuration;
            if (_accumulator < 0.0)
                _accumulator = 0.0;

            Tick += ticks;
            return ticks;
        }
    }
}
