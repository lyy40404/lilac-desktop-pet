using System;

namespace Lilac
{
    // Inertial hem follower: an underdamped spring whose free end follows the
    // body's vertical "up" coordinate.
    //
    // _pos and _vel are the hem's upward position and velocity in the same
    // world frame as "up". The returned value is _target - _pos, i.e. the hem's
    // displacement relative to the body measured positive downward. When the
    // body rises, _pos trails below the target and the result is positive; when
    // the body stops after a fall, the hem keeps moving and the result goes
    // negative before the spring pulls it back with a small overshoot.
    //
    // Between two calls the body target is interpolated linearly from the
    // previous accepted sample to the current one. The spring ODE
    //   x'' + 2*zeta*w0*x' + w0^2*(x - up) = 0
    // is solved analytically over that linear segment (closed form, no frame
    // stepping error). Everything in Step uses value types only, so the hot
    // path allocates nothing.
    internal sealed class Hem
    {
        private const double MinUp = -3.0;
        private const double MaxUp = 8.0;
        private const double MinOffset = -3.0;
        private const double MaxOffset = 3.0;

        // w0 = 22 rad/s, zeta = 0.65 (strictly underdamped). This tuning makes
        // the hem lag clearly during a 6 px / 0.36 s hop, float above the body
        // at touch-down, and rebound only slightly before settling.
        private const double NaturalFrequency = 22.0;
        private const double DampingRatio = 0.65;
        private const double Stiffness = NaturalFrequency * NaturalFrequency;
        private const double Damping = 2.0 * DampingRatio * NaturalFrequency;
        private const double HalfDamping = 0.5 * Damping;
        private static readonly double DampedFrequency =
            Math.Sqrt(Stiffness - HalfDamping * HalfDamping);

        // Guards for the closed form: a reported pause / sub-microsecond frame
        // is treated as a no-op, and absurdly long frames use the decayed
        // steady-tracking limit to avoid huge trigonometric arguments.
        private const double MinStep = 1e-6;
        private const double MaxExactStep = 20.0;

        private double _pos;     // hem upward position, pixels
        private double _vel;     // hem upward velocity, pixels/second
        private double _target;  // last accepted body "up", pixels

        public Hem()
        {
        }

        /// <summary>
        /// Advances the hem by dt seconds. "up" is the body's upward
        /// displacement in pixels and dt is in seconds. Returns the hem's
        /// downward displacement relative to the body, in [-3, 3] pixels.
        /// Non-finite inputs and pauses leave the state unchanged.
        /// </summary>
        public double Step(double up, double dt)
        {
            if (!IsFinite(up) || !IsFinite(dt) || dt <= MinStep)
            {
                return CurrentOffset();
            }

            double target = up;
            if (target < MinUp)
            {
                target = MinUp;
            }
            else if (target > MaxUp)
            {
                target = MaxUp;
            }

            if (dt > MaxExactStep)
            {
                // Over a very long segment the homogeneous response has
                // decayed. For a linearly moving target the particular
                // solution in z = _pos - target is z = -Damping*slope/Stiffness.
                double slopeLong = (target - _target) / dt;
                _pos = target - Damping * slopeLong / Stiffness;
                _vel = slopeLong;
                _target = target;
                return CurrentOffset();
            }

            double h = dt;
            double slope = (target - _target) / h;

            // Relative coordinate z = hemPos - bodyTarget, with the target
            // moving linearly at rate slope over this step:
            //   z'' + Damping*z' + Stiffness*z = -Damping*slope.
            // Its equilibrium is zEq = -Damping*slope/Stiffness, and the
            // underdamped homogeneous part is
            //   exp(-HalfDamping*h) * (a*cos(wd*h) + b*sin(wd*h)).
            double zEquilibrium = -Damping * slope / Stiffness;
            double z0 = _pos - _target;
            double vz0 = _vel - slope;
            double a = z0 - zEquilibrium;
            double b = (vz0 + HalfDamping * a) / DampedFrequency;

            double decay = Math.Exp(-HalfDamping * h);
            double phase = DampedFrequency * h;
            double cosPhase = Math.Cos(phase);
            double sinPhase = Math.Sin(phase);

            double zEnd = zEquilibrium
                + decay * (a * cosPhase + b * sinPhase);
            double vzEnd = decay * (
                -HalfDamping * (a * cosPhase + b * sinPhase)
                + DampedFrequency * (-a * sinPhase + b * cosPhase));

            _pos = target + zEnd;
            _vel = slope + vzEnd;
            _target = target;
            return CurrentOffset();
        }

        private double CurrentOffset()
        {
            double offset = _target - _pos;
            if (offset < MinOffset)
            {
                return MinOffset;
            }
            if (offset > MaxOffset)
            {
                return MaxOffset;
            }
            if (offset == 0.0)
            {
                return 0.0;
            }
            return offset;
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
