using System;
using System.Runtime.InteropServices;
using System.Threading;

static class Microphone
{
    const int Rate = 44100, Count = Rate*32/100;
    [StructLayout(LayoutKind.Sequential, Pack=2)]
    struct Format {
        public ushort type, channels;
        public int rate, bytesPerSecond;
        public ushort align, bits, extra;
    }
    [StructLayout(LayoutKind.Sequential)]
    struct Header {
        public IntPtr data;
        public int length, recorded;
        public IntPtr user;
        public int flags, loops;
        public IntPtr next, reserved;
    }
    [DllImport("winmm.dll")] static extern int waveInOpen(out IntPtr device, uint id, ref Format format, IntPtr cb, IntPtr user, int flags);
    [DllImport("winmm.dll")] static extern int waveInPrepareHeader(IntPtr device, IntPtr header, int size);
    [DllImport("winmm.dll")] static extern int waveInAddBuffer(IntPtr device, IntPtr header, int size);
    [DllImport("winmm.dll")] static extern int waveInStart(IntPtr device);
    [DllImport("winmm.dll")] static extern int waveInReset(IntPtr device);
    [DllImport("winmm.dll")] static extern int waveInUnprepareHeader(IntPtr device, IntPtr header, int size);
    [DllImport("winmm.dll")] static extern int waveInClose(IntPtr device);

    static void Check(int code)
    {
        if (code != 0) throw new InvalidOperationException("Microphone error " + code +
            ". Check the default input device and Windows microphone permissions.");
    }

    public static void Run(Func<bool> stop, Action<double[], int> report)
    {
        var format = new Format { type=1, channels=1, rate=Rate, bytesPerSecond=Rate*2, align=2, bits=16 };
        var headers = new IntPtr[4];
        var data = new IntPtr[4];
        int size = Marshal.SizeOf(typeof(Header)), prepared = 0;
        IntPtr device;
        Check(waveInOpen(out device, uint.MaxValue, ref format, IntPtr.Zero, IntPtr.Zero, 0));
        try {
            for (int i = 0; i < headers.Length; i++) {
                headers[i] = Marshal.AllocHGlobal(size);
                data[i] = Marshal.AllocHGlobal(Count*2);
                Marshal.StructureToPtr(new Header { data=data[i], length=Count*2 }, headers[i], false);
                Check(waveInPrepareHeader(device, headers[i], size));
                prepared++;
                Check(waveInAddBuffer(device, headers[i], size));
            }
            Check(waveInStart(device));
            var raw = new short[Count];
            var block = new double[Count];
            for (int i = 0; !stop(); i = (i+1)%headers.Length) {
                while ((((Header)Marshal.PtrToStructure(headers[i], typeof(Header))).flags & 1) == 0) {
                    if (stop()) return;
                    Thread.Sleep(10);
                }
                Marshal.Copy(data[i], raw, 0, Count);
                Check(waveInAddBuffer(device, headers[i], size));
                for (int j = 0; j < Count; j++) block[j] = raw[j]/32768.0;
                report(block, Rate);
            }
        } finally {
            waveInReset(device);
            for (int i = 0; i < headers.Length; i++) {
                if (i < prepared && waveInUnprepareHeader(device, headers[i], size) != 0) continue;
                Marshal.FreeHGlobal(headers[i]);
                Marshal.FreeHGlobal(data[i]);
            }
            waveInClose(device);
        }
    }
}
