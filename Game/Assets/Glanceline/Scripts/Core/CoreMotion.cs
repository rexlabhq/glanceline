using System;

namespace Glanceline.Core
{
    /// <summary>
    /// Smooth, non-repeating drift for the core target: two sine layers per axis with seeded
    /// frequencies and phases. Speed changes are applied by advancing an internal "motion time",
    /// so the path never jumps when a phase speeds up.
    /// </summary>
    public sealed class CoreMotion
    {
        private const float TwoPi = (float)(Math.PI * 2.0);

        private readonly float _ampX;
        private readonly float _ampY;
        private readonly float _fx1, _fx2, _fy1, _fy2;
        private readonly float _px1, _px2, _py1, _py2;
        private float _tau;

        public CoreMotion(Random rng, float amplitudeX, float amplitudeY)
        {
            if (rng == null)
            {
                throw new ArgumentNullException(nameof(rng));
            }

            _ampX = amplitudeX;
            _ampY = amplitudeY;
            _fx1 = 0.55f + (float)rng.NextDouble() * 0.15f;
            _fx2 = 1.25f + (float)rng.NextDouble() * 0.35f;
            _fy1 = 0.70f + (float)rng.NextDouble() * 0.15f;
            _fy2 = 1.05f + (float)rng.NextDouble() * 0.35f;
            _px1 = (float)rng.NextDouble() * TwoPi;
            _px2 = (float)rng.NextDouble() * TwoPi;
            _py1 = (float)rng.NextDouble() * TwoPi;
            _py2 = (float)rng.NextDouble() * TwoPi;
        }

        public float MotionTime => _tau;

        public void Advance(float motionDelta)
        {
            if (motionDelta > 0f)
            {
                _tau += motionDelta;
            }
        }

        public Vec2 Position => Evaluate(_tau);

        public Vec2 Evaluate(float tau)
        {
            float x = 0.65f * (float)Math.Sin(_fx1 * tau + _px1) + 0.35f * (float)Math.Sin(_fx2 * tau + _px2);
            float y = 0.65f * (float)Math.Sin(_fy1 * tau + _py1) + 0.35f * (float)Math.Cos(_fy2 * tau + _py2);
            return new Vec2(x * _ampX, y * _ampY);
        }
    }
}
