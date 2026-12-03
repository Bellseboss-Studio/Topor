using System;

namespace Topor.Audio.Domain
{
    /// <summary>
    /// Bar math for the Level1 stem loop (135 BPM, 4/4). Pure so it is unit-testable.
    /// A bar is 1.7777... s; four 10-bar stems and one 18-bar stem all wrap on a bar line.
    /// </summary>
    public static class BarGrid
    {
        public const double Bpm = 135.0;
        public const int BeatsPerBar = 4;
        public const double SecondsPerBeat = 60.0 / Bpm;                 // 0.444444...
        public const double SecondsPerBar = SecondsPerBeat * BeatsPerBar; // 1.777777...

        /// <summary>
        /// First bar boundary at or after <paramref name="nowDsp"/>, measured from
        /// <paramref name="originDsp"/>. At an exact boundary it returns that instant.
        /// </summary>
        public static double NextBarBoundary(double originDsp, double nowDsp)
        {
            if (nowDsp <= originDsp) return originDsp + SecondsPerBar;
            double elapsed = nowDsp - originDsp;
            double bars = Math.Ceiling(elapsed / SecondsPerBar);
            return originDsp + bars * SecondsPerBar;
        }
    }
}
