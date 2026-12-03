using System;

namespace Topor.Audio.Domain
{
    /// <summary>
    /// Pure linear-amplitude to decibel conversion. Unity-free so it is unit-testable.
    /// The migration is behaviour-preserving with the previous linear-amplitude VCA behaviour:
    /// 20*log10(v), NOT 20*log10(v*v). 0.5 -> -6.02 dB; 0 -> -80 dB.
    /// </summary>
    public static class VolumeMath
    {
        public const float MinDb = -80f;
        public const float MaxDb = 0f;
        /// <summary>Below this audible amplitude we snap to the floor instead of -inf.</summary>
        public const float MinLinear = 1e-4f;

        /// <summary>Clamps the input to 0..1, then converts to dB clamped to [-80, 0].</summary>
        public static float LinearToDb(float volume01)
        {
            if (volume01 <= 0f) return MinDb;

            float v = volume01 > 1f ? 1f : volume01;
            if (v < MinLinear) return MinDb;

            double db = 20.0 * Math.Log10(v);
            if (db < MinDb) return MinDb;
            if (db > MaxDb) return MaxDb;
            return (float)db;
        }

        /// <summary>Inverse of <see cref="LinearToDb"/> used for base gains authored in dB.</summary>
        public static float DbToLinear(float db)
        {
            if (db <= MinDb) return 0f;
            if (db >= MaxDb) return 1f;
            return (float)Math.Pow(10.0, db / 20.0);
        }
    }
}
