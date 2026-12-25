using System;
using System.IO;
using System.Text;

class Program
{
    static volatile bool stopped;
    internal static string Last { get; private set; }
    static long frames;
    static void Report(double[] samples, int rate)
    {
        string chord = Detector.Analyze(samples, rate);
        if (Last != chord) {
            var time = TimeSpan.FromSeconds((double)frames/rate);
            Console.WriteLine("{0:00}:{1:00}.{2:000}   {3}", (int)time.TotalMinutes,
                time.Seconds, time.Milliseconds, chord);
            Last = chord;
        }
        frames += samples.Length;
    }

    static string Tag(BinaryReader reader)
    {
        return Encoding.ASCII.GetString(reader.ReadBytes(4));
    }

    internal static void Wave(BinaryReader r)
    {
        Last = null;
        frames = 0;
        var s = r.BaseStream;
        if (Tag(r) != "RIFF") throw new InvalidDataException("Expected a RIFF WAV file.");
        long end = 8L + r.ReadUInt32();
        if (Tag(r) != "WAVE" || end > s.Length) throw new InvalidDataException("Invalid WAV header.");
        int channels = 0, rate = 0, bits = 0;
        while (s.Position+8 <= end) {
            string tag = Tag(r);
            long size = r.ReadUInt32(), next = s.Position+size;
            if (next > end) throw new InvalidDataException("Truncated WAV chunk.");
            if (tag == "fmt ") {
                if (size < 16 || r.ReadUInt16() != 1)
                    throw new InvalidDataException("Please export as integer PCM WAV.");
                channels = r.ReadUInt16();
                rate = r.ReadInt32();
                r.ReadUInt32();
                int align = r.ReadUInt16();
                bits = r.ReadUInt16();
                if (channels < 1 || channels > 2 || rate < 8000 || rate > 192000 ||
                    (bits != 16 && bits != 24) || align != channels*bits/8)
                    throw new InvalidDataException("Use mono or stereo 16/24-bit PCM WAV at 8-192 kHz.");
            }
            if (tag == "data") {
                if (rate == 0 || size % (channels*bits/8) != 0 || size < rate/10*channels*bits/8)
                    throw new InvalidDataException("Missing format or invalid audio length (minimum 100 ms).");
                while (!stopped && s.Position < next) {
                    int count = (int)Math.Min(rate*32/100, (next-s.Position)/(channels*bits/8));
                    var block = new double[count];
                    for (int i = 0; i < count; i++)
                        for (int ch = 0; ch < channels; ch++) {
                            int low = bits == 24 ? r.ReadByte() : 0;
                            block[i] += (r.ReadInt16()+low/256.0)/(32768*channels);
                        }
                    if (count >= rate/10) Report(block, rate);
                }
                return;
            }
            s.Position = next+(size%2);
        }
        throw new InvalidDataException("No WAV data found.");
    }

    static int Main(string[] args)
    {
        Console.CancelKeyPress += (sender, e) => { stopped = true; e.Cancel = true; };
        try {
            if (args.Length == 1 && args[0] == "mic") {
                Console.Error.WriteLine("Code Chups | Default microphone | Ctrl+C to stop");
                Microphone.Run(() => stopped, Report);
            } else if (args.Length == 2 && args[0] == "file") {
                using (var r = new BinaryReader(File.OpenRead(args[1]))) Wave(r);
            } else {
                Console.WriteLine(@"Code Chups 1.0  |  Chord detector for Windows

  chups mic              Listen to the default microphone (Ctrl+C to stop)
  chups file ""take.wav""  Analyze a 16/24-bit PCM WAV file
  chups --help           Show this guide

Output shows each change as mm:ss.mmm and a chord name.
A dash means silence or no clear match.");
                return args.Length == 0 || (args.Length == 1 && args[0] == "--help") ? 0 : 2;
            }
            return 0;
        } catch (Exception ex) {
            Console.Error.WriteLine("Code Chups: " + ex.Message);
            return 1;
        }
    }
}

