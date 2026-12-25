using System;

namespace VanDao.Playtest
{
    /// <summary>Frame intervals of the last minute or so, plus the time spent drawing.</summary>
    sealed class FrameStats
    {
        readonly double[] interval = new double[3600];
        readonly double[] work = new double[3600];
        int next, count;

        public void Add(double intervalMs, double workMs)
        {
            interval[next] = intervalMs;
            work[next] = workMs;
            next = (next + 1) % interval.Length;
            count = Math.Min(count + 1, interval.Length);
        }

        public void Reset() { next = count = 0; }

        static double At(double[] sorted, double q) => sorted[Math.Min(sorted.Length - 1, (int)Math.Ceiling(sorted.Length * q) - 1)];

        /// <summary>1% low is the average rate over the slowest 1% of frames.</summary>
        public string Text()
        {
            if (count < 60) return "Đang gom khung hình...";
            var a = new double[count];
            var w = new double[count];
            Array.Copy(interval, a, count);
            Array.Copy(work, w, count);
            Array.Sort(a);
            Array.Sort(w);
            double sum = 0, sumWork = 0, slow = 0;
            int over = 0, worst = Math.Max(1, count / 100);
            for (int i = 0; i < count; i++) { sum += a[i]; sumWork += w[i]; if (a[i] > 33.3) over++; }
            for (int i = 0; i < worst; i++) slow += a[count - 1 - i];
            return $"FPS trung bình {1000 * count / sum:0.0}   1% low {1000 * worst / slow:0.0}\n" +
                   $"Khung hình p95 {At(a, 0.95):0.0} ms   p99 {At(a, 0.99):0.0} ms   quá 33,3 ms: {over}/{count}\n" +
                   $"Thời gian vẽ trung bình {sumWork / count:0.0} ms   p95 {At(w, 0.95):0.0} ms   p99 {At(w, 0.99):0.0} ms\n" +
                   $"RAM tiến trình {Environment.WorkingSet / 1048576} MB   Bộ nhớ C# {GC.GetTotalMemory(false) / 1048576} MB   GC gen0 {GC.CollectionCount(0)}";
        }
    }
}
