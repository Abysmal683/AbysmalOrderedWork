using System;
using System.Globalization;

namespace AbysmalOrderedWork.Core
{
    /// <summary>Pure elapsed-time conversion for Stopwatch timestamp deltas.</summary>
    public static class FrameTimingRules
    {
        public static double ElapsedMilliseconds(long startTimestamp, long endTimestamp,
            long frequency)
        {
            if (frequency <= 0 || endTimestamp <= startTimestamp)
            {
                return 0d;
            }
            return (endTimestamp - startTimestamp) * 1000d / frequency;
        }
    }

    /// <summary>
    /// Bounded accumulator for Work Control frame timings. Each sample adds one
    /// frame; <see cref="AddSample"/> returns a formatted summary and resets the
    /// window when the frame or tick window is reached, otherwise null. No
    /// per-frame string allocation occurs until a summary is due.
    /// </summary>
    public sealed class FrameTimingAccumulator
    {
        public const int SummaryFrameInterval = 250;
        public const int SummaryTickInterval = 60;

        private int frameCount;
        private int windowStartTick;
        private double totalMs;
        private double topMs;
        private double paletteMs;
        private double gridMs;
        private double maxMs;

        public int FrameCount
        {
            get { return frameCount; }
        }

        public string? AddSample(double total, double top, double palette, double grid,
            int tick)
        {
            total = Sanitize(total);
            top = Sanitize(top);
            palette = Sanitize(palette);
            grid = Sanitize(grid);
            if (frameCount == 0 || tick < windowStartTick)
            {
                Reset();
                windowStartTick = tick;
            }
            frameCount++;
            totalMs += total;
            topMs += top;
            paletteMs += palette;
            gridMs += grid;
            if (total > maxMs)
            {
                maxMs = total;
            }
            if (frameCount < SummaryFrameInterval
                && tick - windowStartTick < SummaryTickInterval)
            {
                return null;
            }
            string summary = FormatSummary(tick);
            Reset();
            return summary;
        }

        private string FormatSummary(int tick)
        {
            return string.Format(CultureInfo.InvariantCulture,
                "WorkControl frame timing: frames={0} avg={1:0.00}ms max={2:0.00}ms top={3:0.00}ms palette={4:0.00}ms grid={5:0.00}ms tick={6}",
                frameCount, totalMs / frameCount, maxMs, topMs / frameCount,
                paletteMs / frameCount, gridMs / frameCount, tick);
        }

        private void Reset()
        {
            frameCount = 0;
            windowStartTick = 0;
            totalMs = 0d;
            topMs = 0d;
            paletteMs = 0d;
            gridMs = 0d;
            maxMs = 0d;
        }

        private static double Sanitize(double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0d)
            {
                return 0d;
            }
            return value;
        }
    }
}
