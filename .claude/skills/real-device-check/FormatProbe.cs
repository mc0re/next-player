// Silent probe for output mixer stage 2: the endpoints' mix formats and whether Wave Out, DirectSound and WASAPI
// (shared) open and run with a plain IEEE float format and with WaveFormatExtensible (float) at the mix rate.
// Every stream plays digital silence (zeros) only. Usage: FormatProbe.exe <out-file>
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using NAudio.CoreAudioApi;
using NAudio.Wave;

class CountingSilence : IWaveProvider
{
    public WaveFormat WaveFormat { get; private set; }
    public int Reads, MinBytes = int.MaxValue, MaxBytes; public long FirstMs = -1, LastMs;
    readonly System.Diagnostics.Stopwatch mClock = System.Diagnostics.Stopwatch.StartNew();
    public CountingSilence(WaveFormat f) { WaveFormat = f; }
    public int Read(byte[] buffer, int offset, int count)
    {
        for (int i = 0; i < count; i++) buffer[offset + i] = 0;
        lock (this)
        {
            Reads++; MinBytes = Math.Min(MinBytes, count); MaxBytes = Math.Max(MaxBytes, count);
            if (FirstMs < 0) FirstMs = mClock.ElapsedMilliseconds; LastMs = mClock.ElapsedMilliseconds;
        }
        return count;
    }
}

static class Program
{
    [DllImport("winmm.dll", EntryPoint = "waveOutMessage")]
    static extern int WaveOutMessageSize(IntPtr id, int msg, ref IntPtr size, IntPtr unused);
    [DllImport("winmm.dll", EntryPoint = "waveOutMessage")]
    static extern int WaveOutMessageBuffer(IntPtr id, int msg, IntPtr buffer, IntPtr size);

    static TextWriter sOut;
    static void Say(string s) { Console.WriteLine(s); sOut.WriteLine(s); sOut.Flush(); }

    static int GetMask(WaveFormat f)
    {
        if (!(f is WaveFormatExtensible)) return 0;
        IntPtr p = Marshal.AllocHGlobal(Marshal.SizeOf(f));
        try { Marshal.StructureToPtr(f, p, false); return Marshal.ReadInt32(p, 20); }
        finally { Marshal.FreeHGlobal(p); }
    }

    static string Describe(WaveFormat f)
    {
        var ext = f as WaveFormatExtensible;
        return string.Format("{0} Hz, {1} ch, {2} bit, {3}{4}", f.SampleRate, f.Channels, f.BitsPerSample, f.Encoding,
            ext == null ? "" : string.Format(" sub {0}, mask 0x{1:X}, marshal size {2}", ext.SubFormat, GetMask(f), Marshal.SizeOf(f)));
    }

    static string WaveOutEndpoint(int dev)
    {
        IntPtr size = IntPtr.Zero;
        if (WaveOutMessageSize(new IntPtr(dev), 0x812, ref size, IntPtr.Zero) != 0) return null;
        IntPtr buf = Marshal.AllocHGlobal(size);
        try { return WaveOutMessageBuffer(new IntPtr(dev), 0x811, buf, size) == 0 ? Marshal.PtrToStringUni(buf) : null; }
        finally { Marshal.FreeHGlobal(buf); }
    }

    static void Run(string label, Func<IWavePlayer> create, WaveFormat format, int ms)
    {
        var src = new CountingSilence(format);
        Exception stopped = null; bool isStopped = false;
        var t0 = System.Diagnostics.Stopwatch.StartNew();
        try
        {
            using (var pl = create())
            {
                pl.PlaybackStopped += (s, a) => { stopped = a.Exception; isStopped = true; };
                pl.Init(src);
                long init = t0.ElapsedMilliseconds;
                pl.Play();
                Thread.Sleep(ms);
                int reads; long first, last; int min, max;
                lock (src) { reads = src.Reads; first = src.FirstMs; last = src.LastMs; min = src.MinBytes; max = src.MaxBytes; }
                bool early = isStopped;
                pl.Stop();
                Say(string.Format("  {0}: init {1} ms; {2} reads, {3}..{4} bytes ({5:0.0}..{6:0.0} ms), first read {7} ms after start{8}",
                    label, init, reads, min == int.MaxValue ? 0 : min, max,
                    (min == int.MaxValue ? 0 : min) * 1000.0 / format.AverageBytesPerSecond, max * 1000.0 / format.AverageBytesPerSecond,
                    first, early ? string.Format("; STOPPED early: {0}", stopped == null ? "no error" : stopped.Message) : ""));
            }
        }
        catch (Exception ex) { Say(string.Format("  {0}: FAILED {1}: {2}", label, ex.GetType().Name, ex.Message)); }
    }

    [STAThread]
    static int Main(string[] args)
    {
        using (sOut = new StreamWriter(args.Length > 0 ? args[0] : "probe.txt"))
        {
            Say("Process " + (IntPtr.Size * 8) + "-bit, " + Thread.CurrentThread.GetApartmentState());
            var mix = new Dictionary<string, WaveFormat>();
            var names = new Dictionary<string, string>();
            using (var en = new MMDeviceEnumerator())
            {
                string defId = en.HasDefaultAudioEndpoint(DataFlow.Render, Role.Console) ? en.GetDefaultAudioEndpoint(DataFlow.Render, Role.Console).ID : null;
                Say("== WASAPI endpoints (default console " + defId + ")");
                foreach (var d in en.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
                {
                    using (var client = d.AudioClient)
                    {
                        var f = client.MixFormat;
                        mix[d.ID] = f; names[d.ID] = d.FriendlyName;
                        string speakers = "?";
                        try { var p = d.Properties[PropertyKeys.PKEY_AudioEndpoint_PhysicalSpeakers]; speakers = string.Format("0x{0:X}", p.Value); } catch (Exception ex) { speakers = ex.Message; }
                        Say(string.Format("'{0}': {1}; physical speakers {2}; period default {3} ms",
                            d.FriendlyName, Describe(f), speakers, client.DefaultDevicePeriod / 10000.0));
                    }
                }

                Say("== Wave Out");
                for (int dev = -1; dev < WaveOutEvent.DeviceCount; dev++)
                {
                    var caps = WaveOutEvent.GetCapabilities(dev);
                    string ep = dev < 0 ? defId : WaveOutEndpoint(dev);
                    Say(string.Format("device {0} '{1}': {2} ch (caps), endpoint {3}", dev, caps.ProductName, caps.Channels,
                        ep != null && names.ContainsKey(ep) ? names[ep] : "?"));
                    if (ep == null || !mix.ContainsKey(ep)) continue;
                    var m = mix[ep];
                    int d1 = dev;
                    Run("float " + m.SampleRate + " 100 ms / 3", () => new WaveOutEvent { DeviceNumber = d1, DesiredLatency = 100, NumberOfBuffers = 3 },
                        WaveFormat.CreateIeeeFloatWaveFormat(m.SampleRate, m.Channels), 600);
                    Run("extensible float " + m.SampleRate + " 100 ms / 3", () => new WaveOutEvent { DeviceNumber = d1, DesiredLatency = 100, NumberOfBuffers = 3 },
                        new WaveFormatExtensible(m.SampleRate, 32, m.Channels, GetMask(m)), 600);
                }

                Say("== DirectSound");
                foreach (var ds in DirectSoundOut.Devices)
                {
                    string ep = null;
                    if (ds.Guid == Guid.Empty) ep = defId;
                    else foreach (var d in en.EnumerateAudioEndPoints(DataFlow.Render, DeviceState.Active))
                        {
                            var props = d.Properties;
                            if (props.Contains(PropertyKeys.PKEY_AudioEndpoint_GUID) && Guid.Parse((string)props[PropertyKeys.PKEY_AudioEndpoint_GUID].Value) == ds.Guid) ep = d.ID;
                        }
                    Say(string.Format("'{0}' {1}: endpoint {2}", ds.Description, ds.Guid, ep != null && names.ContainsKey(ep) ? names[ep] : "?"));
                    if (ep == null || !mix.ContainsKey(ep)) continue;
                    var m = mix[ep];
                    var g = ds.Guid;
                    Run("float " + m.SampleRate + " 50 ms", () => new DirectSoundOut(g, 50), WaveFormat.CreateIeeeFloatWaveFormat(m.SampleRate, m.Channels), 600);
                    Run("extensible float " + m.SampleRate + " 50 ms", () => new DirectSoundOut(g, 50), new WaveFormatExtensible(m.SampleRate, 32, m.Channels, GetMask(m)), 600);
                }

                Say("== WASAPI shared, event sync");
                foreach (var id in mix.Keys.ToList())
                {
                    var m = mix[id];
                    Say("'" + names[id] + "'");
                    string id1 = id;
                    Func<IWavePlayer> make = () => new WasapiOut(en.GetDevice(id1), AudioClientShareMode.Shared, true, 50);
                    Run("float " + m.SampleRate + " 50 ms", make, WaveFormat.CreateIeeeFloatWaveFormat(m.SampleRate, m.Channels), 600);
                    Run("extensible float " + m.SampleRate + " 50 ms", make, new WaveFormatExtensible(m.SampleRate, 32, m.Channels, GetMask(m)), 600);
                    Run("float 44100 (other rate) 50 ms", make, WaveFormat.CreateIeeeFloatWaveFormat(44100, m.Channels), 600);
                }
            }
        }
        return 0;
    }
}
