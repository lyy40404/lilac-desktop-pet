using System;

namespace Lilac
{
    /// <summary>
    /// Three cascaded, velocity-carrying damped springs. Stage 0 (near) follows
    /// the step target, stage 1 (middle) follows stage 0 and stage 2 (far)
    /// follows stage 1. Each stage is semi-implicitly integrated with a fixed
    /// maximum substep; the hot path allocates nothing.
    /// </summary>
    internal sealed class SpringChain
    {
        private const int StageCount = 3;

        // A single Step call advances by at most 50 ms, regardless of how large
        // (or infinite) dt is. Integration uses at most 1/480 s per substep.
        private const double MaxFrameDt = 0.05;
        private const double MaxSubstep = 1.0 / 480.0;

        // The near stage is almost critically damped and sets the main lag.
        // The middle and far stages are progressively lighter, producing only
        // a small, bounded overshoot at the far end.
        private static readonly double[] NaturalFrequency = { 12.0, 16.0, 24.0 };
        private static readonly double[] DampingRatio = { 0.90, 0.65, 0.55 };

        private readonly double[] _position = new double[StageCount];
        private readonly double[] _velocity = new double[StageCount];
        private readonly double[] _stiffness = new double[StageCount];
        private readonly double[] _damping = new double[StageCount];
        private double _target;

        public SpringChain()
        {
            for (int i = 0; i < StageCount; i++)
            {
                double w = NaturalFrequency[i];
                _stiffness[i] = w * w;
                _damping[i] = 2.0 * DampingRatio[i] * w;
            }
        }

        /// <summary>
        /// Read-only output: 0 = near, 1 = middle, 2 = far. Values are clamped
        /// to the normalized range [-1, 1].
        /// </summary>
        public double this[int i]
        {
            get
            {
                if (i < 0 || i >= StageCount)
                {
                    throw new ArgumentOutOfRangeException("i");
                }

                double value = _position[i];
                if (value > 1.0)
                {
                    return 1.0;
                }
                if (value < -1.0)
                {
                    return -1.0;
                }
                return value;
            }
        }

        /// <summary>
        /// Advances the chain by dt seconds toward target. A non-positive or
        /// NaN dt is a no-op. dt above 50 ms is truncated to 50 ms. Targets
        /// outside [-1, 1] are clamped; a NaN target keeps the previous target.
        /// </summary>
        public void Step(double target, double dt)
        {
            if (double.IsNaN(dt) || dt <= 0.0)
            {
                return;
            }

            double next;
            if (double.IsNaN(target))
            {
                next = _target;
            }
            else if (target > 1.0)
            {
                next = 1.0;
            }
            else if (target < -1.0)
            {
                next = -1.0;
            }
            else
            {
                next = target;
            }

            _target = next;

            if (dt > MaxFrameDt)
            {
                dt = MaxFrameDt;
            }

            int steps = (int)Math.Ceiling(dt / MaxSubstep);
            if (steps < 1)
            {
                steps = 1;
            }
            double h = dt / steps;

            for (int s = 0; s < steps; s++)
            {
                double previous = _target;
                for (int i = 0; i < StageCount; i++)
                {
                    double position = _position[i];
                    double velocity = _velocity[i];
                    double acceleration = _stiffness[i] * (previous - position) - _damping[i] * velocity;
                    velocity += acceleration * h;
                    position += velocity * h;
                    _velocity[i] = velocity;
                    _position[i] = position;
                    previous = position;
                }
            }
        }
    }
}
