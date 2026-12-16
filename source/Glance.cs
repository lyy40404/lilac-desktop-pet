using System;

namespace Lilac
{
    /// <summary>
    /// A short, cooldown-gated glance. A successful TryStart captures one
    /// normalised target; Sample then returns that target scaled by an
    /// ease-in / hold / ease-out weight that reaches zero again at 0.64 s.
    /// Failed attempts, Cancel and expiry never renew or clear the cooldown.
    /// </summary>
    internal sealed class Glance
    {
        // Timeline (seconds, cumulative):
        //   0.00 - 0.10  ease-in  (weight 0 -> 1)
        //   0.10 - 0.32  hold     (weight 1)
        //   0.32 - 0.64  ease-out (weight 1 -> 0, back at the centre)
        private const double EaseInSeconds = 0.10;
        private const double EaseOutStartSeconds = 0.32;
        private const double TotalSeconds = 0.64;

        private bool _hasSuccess;
        private double _lastSuccessTime;
        private bool _active;
        private double _startTime;
        private double _targetX;
        private double _targetY;

        public Glance()
        {
            _hasSuccess = false;
            _lastSuccessTime = 0.0;
            _active = false;
            _startTime = 0.0;
            _targetX = 0.0;
            _targetY = 0.0;
        }

        /// <summary>
        /// Attempts to start one glance at <paramref name="now"/> towards the
        /// normalised position (<paramref name="x"/>, <paramref name="y"/>).
        /// Succeeds only when the direction is valid and, after a previous
        /// success, when now - lastSuccess &gt;= cooldown. Rejected calls do
        /// not modify any state, so frequent events cannot renew the cooldown.
        /// </summary>
        public bool TryStart(double now, double x, double y, double cooldown)
        {
            if (!IsFinite(now) || !IsFinite(cooldown) || cooldown <= 0.0)
            {
                return false;
            }

            double tx;
            double ty;
            if (!TrySanitizeDirection(x, y, out tx, out ty))
            {
                return false;
            }

            if (_hasSuccess && !((now - _lastSuccessTime) >= cooldown))
            {
                return false;
            }

            _hasSuccess = true;
            _lastSuccessTime = now;
            _active = true;
            _startTime = now;
            _targetX = tx;
            _targetY = ty;
            return true;
        }

        /// <summary>
        /// Ends the current glance. The cooldown is measured from the last
        /// successful TryStart and is deliberately left untouched.
        /// </summary>
        public void Cancel()
        {
            _active = false;
            _targetX = 0.0;
            _targetY = 0.0;
        }

        /// <summary>
        /// Returns whether a glance is active at <paramref name="now"/> and
        /// outputs the captured target multiplied by the current weight.
        /// When inactive, invalid or expired, outputs (0, 0) and returns false.
        /// </summary>
        public bool Sample(double now, out double x, out double y)
        {
            x = 0.0;
            y = 0.0;

            if (!_active || !IsFinite(now))
            {
                return false;
            }

            double elapsed = now - _startTime;
            if (!(elapsed >= 0.0))
            {
                // Clock moved backwards: give no sample and keep the glance.
                return false;
            }
            if (elapsed >= TotalSeconds)
            {
                _active = false;
                _targetX = 0.0;
                _targetY = 0.0;
                return false;
            }

            double weight = Weight(elapsed);
            double ox = _targetX * weight;
            double oy = _targetY * weight;
            if (!IsFinite(ox) || !IsFinite(oy))
            {
                return false;
            }

            ClampLength(ref ox, ref oy);
            x = ox;
            y = oy;
            return true;
        }

        private static double Weight(double elapsed)
        {
            if (elapsed < EaseInSeconds)
            {
                double u = elapsed / EaseInSeconds;
                return SmoothStep(u);
            }
            if (elapsed < EaseOutStartSeconds)
            {
                return 1.0;
            }
            double v = (elapsed - EaseOutStartSeconds) / (TotalSeconds - EaseOutStartSeconds);
            if (v <= 0.0)
            {
                return 1.0;
            }
            if (v >= 1.0)
            {
                return 0.0;
            }
            return 1.0 - SmoothStep(v);
        }

        private static double SmoothStep(double u)
        {
            if (u <= 0.0)
            {
                return 0.0;
            }
            if (u >= 1.0)
            {
                return 1.0;
            }
            return u * u * (3.0 - 2.0 * u);
        }

        private static bool TrySanitizeDirection(double x, double y, out double tx, out double ty)
        {
            tx = 0.0;
            ty = 0.0;
            if (!IsFinite(x) || !IsFinite(y))
            {
                return false;
            }

            double ax = Math.Abs(x);
            double ay = Math.Abs(y);
            double m = ax > ay ? ax : ay;
            if (m == 0.0)
            {
                return false;
            }

            // Divide by the larger component first so |x|, |y| near
            // double.MaxValue cannot overflow.
            double ux = x / m;
            double uy = y / m;
            double ulen = Math.Sqrt(ux * ux + uy * uy);
            if (!IsFinite(ulen) || ulen <= 0.0)
            {
                return false;
            }

            if (m > 1.0 / ulen)
            {
                // Input was longer than 1: keep the direction, clamp to unit length.
                tx = ux / ulen;
                ty = uy / ulen;
            }
            else
            {
                // Already inside the unit disc: keep magnitude and direction.
                tx = x;
                ty = y;
            }
            return true;
        }

        private static void ClampLength(ref double x, ref double y)
        {
            double len2 = x * x + y * y;
            if (IsFinite(len2) && len2 > 1.0)
            {
                double len = Math.Sqrt(len2);
                if (len > 0.0)
                {
                    x = x / len;
                    y = y / len;
                }
            }
        }

        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
