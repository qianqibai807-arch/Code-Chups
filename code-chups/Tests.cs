using System;
using System.IO;
using System.Text;

class Tests
{
    // Independent, isolated test frames. No playback or audio files.
    static double[] Frame(int root, int[] intervals, int rate)
    {
        var x = new double[rate*32/100];
        foreach (int interval in intervals) {
            double frequency = 440*Math.Pow(2,(root+interval-21)/12.0);
            for (int i = 0; i < x.Length; i++)
                x[i] += 0.18*Math.Sin(2*Math.PI*frequency*i/rate);
        }
        return x;
    }

    static void Expect(string expected, string actual)
    {
        if (actual != expected) throw new Exception("Expected "+expected+", got "+actual);
    }

    static void Main()
    {
        var names = "C C# D D# E F F# G G# A A# B".Split();
        var types = new[]{"","m","dim","7","maj7","m7"};
        var forms = new[]{ new[]{0,4,7},new[]{0,3,7},new[]{0,3,6},
            new[]{0,4,7,10},new[]{0,4,7,11},new[]{0,3,7,10} };
        foreach (int rate in new[]{8000,44100,48000}) {
            for (int root = 0; root < 12; root++)
                for (int t = 0; t < forms.Length; t++)
                    Expect(names[root]+types[t], Detector.Analyze(Frame(root,forms[t],rate), rate));
            Expect("-", Detector.Analyze(Frame(0,new[]{0},rate),rate));
            Expect("-", Detector.Analyze(new double[rate/3],rate));
        }
        foreach (int bits in new[]{16,24})
            foreach (int channels in new[]{1,2}) {
                var stream = new MemoryStream();
                var w = new BinaryWriter(stream);
                var samples = Frame(0, forms[0], 44100);
                int align = bits/8*channels, bytes = samples.Length*align;
                w.Write(Encoding.ASCII.GetBytes("RIFF")); w.Write(36+bytes);
                w.Write(Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16);
                w.Write((short)1); w.Write((short)channels); w.Write(44100);
                w.Write(44100*align); w.Write((short)align); w.Write((short)bits);
                w.Write(Encoding.ASCII.GetBytes("data")); w.Write(bytes);
                foreach (double v in samples)
                    for (int c = 0; c < channels; c++) {
                        int value = (int)(v*8388607);
                        if (bits == 24) w.Write((byte)value);
                        w.Write((short)(value>>8));
                    }
                stream.Position = 0;
                Program.Wave(new BinaryReader(stream));
                Expect("C",Program.Last);
            }
        Console.WriteLine("PASS: 216 chord frames, 6 negative cases, 4 WAV layouts.");
    }
}
