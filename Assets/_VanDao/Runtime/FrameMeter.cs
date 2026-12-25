using System;
using UnityEngine;

namespace VanDao
{
    public struct FrameReport
    {
        public int Frames, Over33;
        public double Fps, Low1, P95, P99, Worst, Cpu, Gpu;
        public bool HasCpuGpu;
    }

    /// <summary>Real time between frames, plus CPU and GPU time where the driver reports it. 1% low is the average rate over the slowest 1% of frames.</summary>
    public sealed class FrameMeter
    {
        readonly double[] interval;
        readonly double[] sorted;
        readonly FrameTiming[] timing = new FrameTiming[1];
        int next, count, timed;
        double cpu, gpu;

        public FrameMeter(int capacity) { interval = new double[capacity]; sorted = new double[capacity]; }

        public int Count => count;

        public void Add(double ms)
        {
            interval[next] = ms;
            next = (next + 1) % interval.Length;
            count = Math.Min(count + 1, interval.Length);
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, timing) == 1 && timing[0].cpuFrameTime > 0) { cpu += timing[0].cpuMainThreadFrameTime; gpu += timing[0].gpuFrameTime; timed++; }
        }

        public void Reset() { next = count = timed = 0; cpu = gpu = 0; }

        public FrameReport Read()
        {
            var r = new FrameReport { Frames = count };
            if (count == 0) return r;
            Array.Copy(interval, sorted, count);
            Array.Sort(sorted, 0, count);
            double sum = 0, slow = 0;
            int worst = Math.Max(1, count / 100);
            for (int i = 0; i < count; i++) { sum += sorted[i]; if (sorted[i] > 33.3) r.Over33++; }
            for (int i = 0; i < worst; i++) slow += sorted[count - 1 - i];
            r.Fps = 1000 * count / sum;
            r.Low1 = 1000 * worst / slow;
            r.P95 = sorted[Math.Min(count - 1, (int)Math.Ceiling(count * 0.95) - 1)];
            r.P99 = sorted[Math.Min(count - 1, (int)Math.Ceiling(count * 0.99) - 1)];
            r.Worst = sorted[count - 1];
            r.HasCpuGpu = timed > 0 && gpu > 0;
            if (timed > 0) { r.Cpu = cpu / timed; r.Gpu = gpu / timed; }
            return r;
        }
    }
}
