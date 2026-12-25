using System;
using System.Linq;
using System.Numerics;

static class Detector
{
    static readonly string[] Names = "C C# D D# E F F# G G# A A# B".Split();
    static readonly string[] Types = { "", "m", "dim", "7", "maj7", "m7" };
    static readonly int[][] Shapes = {
        new[]{0,4,7}, new[]{0,3,7}, new[]{0,3,6},
        new[]{0,4,7,10}, new[]{0,4,7,11}, new[]{0,3,7,10}
    };

    static void Transform(Complex[] x)
    {
        int n = x.Length;
        for (int i = 1, j = 0; i < n; i++) {
            int bit = n >> 1;
            while ((j & bit) != 0) { j ^= bit; bit >>= 1; }
            j ^= bit;
            if (i < j) { var tmp = x[i]; x[i] = x[j]; x[j] = tmp; }
        }
        for (int size = 2; size <= n; size *= 2) {
            var step = Complex.FromPolarCoordinates(1, -2*Math.PI/size);
            for (int start = 0; start < n; start += size) {
                var w = Complex.One;
                for (int i = start; i < start + size/2; i++) {
                    var a = x[i];
                    var b = w*x[i+size/2];
                    x[i] = a+b;
                    x[i+size/2] = a-b;
                    w *= step;
                }
            }
        }
    }

    public static string Analyze(double[] samples, int rate)
    {
        int count = samples.Length;
        if (count < rate/10 || samples.Average(v => v*v) < 0.000004) return "-";
        int n = 1;
        while (n < count*2) n *= 2;
        var fft = new Complex[n];
        for (int i = 0; i < count; i++)
            fft[i] = samples[i]*(0.5-0.5*Math.Cos(2*Math.PI*i/(count-1)));
        Transform(fft);

        // Interpolate local peaks, then fold octaves into twelve pitch classes.
        var pitch = new double[12];
        double hz = (double)rate/n;
        double energy = 0;
        for (int k = 1; k*hz < 1600; k++) {
            double b = fft[k].Magnitude;
            energy += b*b;
            if (k*hz < 55 || b <= 0) continue;
            double a = fft[k-1].Magnitude, c = fft[k+1].Magnitude;
            if (b <= a || b < c) continue;
            double f = hz*(k + 0.5*(a-c)/(a-2*b+c));
            double midi = 69+12*Math.Log(f/440,2);
            int note = (int)Math.Round(midi);
            if (Math.Abs(midi-note) < 0.38)
                pitch[note%12] = Math.Max(pitch[note%12], b);
        }
        double max = pitch.Max();
        if (max == 0 || max*max < energy*0.015) return "-";
        double total = pitch.Sum();
        double best = 0;
        string label = "-";
        for (int root = 0; root < 12; root++)
            for (int t = 0; t < Shapes.Length; t++) {
                var notes = Shapes[t].Select(i => pitch[(root+i)%12]).ToArray();
                double sum = notes.Sum();
                if (notes.Min() < max*0.23 || sum < total*0.64) continue;
                double score = sum - max*0.32*(notes.Length-3);
                if (score > best) { best = score; label = Names[root]+Types[t]; }
            }
        return label;
    }
}
