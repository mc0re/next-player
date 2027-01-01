// Silent ASIO4ALL check of the output mixer (stage 1): two outputs on the driver's two channels, two files through
// the real NAudioPlayer at once. The device gets digital silence: the recorder (ITestDataWriter) copies the mix and
// zeroes the buffer before the driver converts it; the sources are at -80 dBFS besides.
// Usage: AsioHost.exe run <out-dir> | AsioHost.exe probe   (probe: open, init and play silence 300 ms, then close)
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using AudioChannelLibrary;
using AudioPlayerLibrary;
using Common;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using NextPlayer;
using PlayerTests;

class Recorder : ITestDataWriter
{
    public readonly List<float> Samples = new List<float>();
    public int Reads, MinCount = int.MaxValue, MaxCount; public long FirstReadMs = -1, FirstSoundMs = -1; public readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew();
    public void Write(IChannel ph, float[] buffer, int offset, int requestedCount, int producedCount)
    {
        lock (Samples)
        {
            Reads++; if (FirstReadMs < 0) FirstReadMs = Clock.ElapsedMilliseconds; if (FirstSoundMs < 0) for (int k = 0; k < producedCount; k++) if (buffer[offset + k] != 0) { FirstSoundMs = Clock.ElapsedMilliseconds; break; }
            MinCount = Math.Min(MinCount, producedCount);
            MaxCount = Math.Max(MaxCount, producedCount);
            for (int i = 0; i < producedCount; i++) { Samples.Add(buffer[offset + i]); buffer[offset + i] = 0f; }
        }
    }
}

class MessageLog : IMessageLog
{
    readonly TextWriter mOut;
    public MessageLog(TextWriter o) { mOut = o; }
    void Line(string kind, string f, object[] a) { lock (mOut) mOut.WriteLine("  [{0}] {1}", kind, a == null || a.Length == 0 ? f : string.Format(f, a)); }
    public void ClearLog(string reason, string shortReason) { }
    public void LogKeyError(string f, params object[] a) { Line("key", f, a); }
    public void LogLicenseWarning(string f, params object[] a) { }
    public void LogFileError(string f, params object[] a) { Line("file", f, a); }
    public void LogAudioError(string f, params object[] a) { Line("audio", f, a); }
    public void LogWarning(string f, params object[] a) { Line("warning", f, a); }
    public void LogInformation(string f, params object[] a) { Line("information", f, a); }
    public void LogPowerPointError(string f, params object[] a) { }
    public void LogTriggerInfo(IEnumerable<TriggerSummary> l) { }
    public void LogDurationWork(bool w) { }
    public void LogWaveformWork(bool w) { }
    public void LogTriggerMessage(string f, params object[] a) { }
    public void LogVoiceInfo(VoiceMessages m, params object[] a) { }
    public void LogFileCacheInfo(int s) { }
    public void LogSampleCacheInfo(int s) { }
    public void LogFigureCacheInfo(long s) { }
    public void LogCommandExecuted(CommandMessages m, params object[] a) { }
}

static class Program
{
    const string Driver = "ASIO4ALL v2";

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "probe") return Probe();
        if (args.Length > 0 && args[0] == "startup") return Startup();
        string outDir = args.Length > 1 ? args[1] : ".";
        Directory.CreateDirectory(outDir);
        using (var log = new StreamWriter(Path.Combine(outDir, "asio-host.txt")) { AutoFlush = true })
        {
            var o = TextWriter.Synchronized(TextWriter.Synchronized(log));
            Action<string> say = s => { o.WriteLine(s); Console.WriteLine(s); };
            try { return Run(say, o, outDir); }
            catch (Exception ex) { say("FAILED: " + ex); return 1; }
        }
    }

    static int Probe()
    {
        try
        {
            using (var asio = new AsioOut(Driver))
            {
                asio.Init(new SilenceProvider(WaveFormat.CreateIeeeFloatWaveFormat(44100, 2)));
                asio.Play();
                Thread.Sleep(300);
                asio.Stop();
            }
            Console.WriteLine("probe: opened, played silence and closed the driver");
            return 0;
        }
        catch (Exception ex) { Console.WriteLine("probe: failed: " + ex.GetBaseException().Message); return 2; }
    }

    // Open the host three times without a sound: time of the open and of the first buffer the driver asks for
    static int Startup()
    {
        InterfaceMapper.SetInstance<IVolumeConfiguration>(new TestConfig());
        InterfaceMapper.SetInstance<IMessageLog>(new MessageLog(Console.Out));
        InterfaceMapper.SetType<IAudioOutputInterface, AsioAudioInterface>();
        var storage = new TestAudioEnvironmentStorage("1");
        var asio = (AsioAudioInterface)storage.Physical[0].AudioInterface;
        asio.DriverName = Driver;
        asio.Channels = 2;
        InterfaceMapper.SetInstance<IAudioEnvironmentStorage>(storage);
        var hosts = new OutputDeviceHosts((ex, m) => Console.WriteLine("  [log] " + m + (ex == null ? "" : ": " + ex.Message)));
        for (int i = 0; i < 3; i++)
        {
            var rec = new Recorder();
            InterfaceMapper.SetInstance<ITestDataWriter>(rec);
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var host = hosts.Acquire(storage.Physical[0]);
            long opened = sw.ElapsedMilliseconds;
            bool read = SpinWait.SpinUntil(() => { lock (rec.Samples) return rec.Reads > 0; }, 5000);
            long first = sw.ElapsedMilliseconds;
            Thread.Sleep(300);
            int reads; lock (rec.Samples) reads = rec.Reads;
            Console.WriteLine("open {0}: Acquire returned after {1} ms, first buffer at {2} ms ({3}), {4} reads by {5} ms",
                i + 1, opened, first, read ? "ok" : "none", reads, sw.ElapsedMilliseconds);
            hosts.Release(host);
            SpinWait.SpinUntil(() => !asio.IsDeviceInUse, 5000);
        }
        return 0;
    }


    static string RunProbe()
    {
        var psi = new System.Diagnostics.ProcessStartInfo(System.Reflection.Assembly.GetExecutingAssembly().Location, "probe")
        { UseShellExecute = false, RedirectStandardOutput = true, CreateNoWindow = true };
        using (var p = System.Diagnostics.Process.Start(psi))
        {
            string text = p.StandardOutput.ReadToEnd().Trim();
            p.WaitForExit(10000);
            return text + " (exit " + p.ExitCode + ")";
        }
    }

    static readonly System.Diagnostics.Stopwatch sw0 = System.Diagnostics.Stopwatch.StartNew();

    static int Run(Action<string> say, TextWriter o, string outDir)
    {
        say("Process " + (IntPtr.Size * 8) + "-bit, " + Thread.CurrentThread.GetApartmentState());
        InterfaceMapper.SetInstance<IVolumeConfiguration>(new TestConfig { VolumeBlendMilliseconds = 0 });
        InterfaceMapper.SetInstance<IMessageLog>(new MessageLog(o));
        var rec = new Recorder();
        InterfaceMapper.SetInstance<ITestDataWriter>(rec);
        InterfaceMapper.SetType<IAudioOutputInterface, AsioAudioInterface>();

        // Two outputs on the driver's two channels; links of logical channel 1 to both
        var storage = new TestAudioEnvironmentStorage("1;1");
        foreach (var ph in storage.Physical)
        {
            var asio = (AsioAudioInterface)ph.AudioInterface;
            asio.DriverName = Driver;
            asio.Channels = 2;
        }
        storage.Physical[1].DeviceChannel = 2;
        InterfaceMapper.SetInstance<IAudioEnvironmentStorage>(storage);

        // -80 dBFS: 0.2 s silence, then a step; file B a different level so the sum shows
        var hosts = new OutputDeviceHosts((ex, m) => say(string.Format("  [log {0} ms] {1}{2}", sw0.ElapsedMilliseconds, m, ex == null ? "" : ": " + ex.Message)));
        InterfaceMapper.SetInstance<IOutputDeviceHosts>(hosts);

        var players = new List<NAudioPlayer>();
        var ended = new CountdownEvent(2);
        string[] defs = { "0 x 8820; 0.0001 x 88200", "0 x 8820; 0.0002 x 88200" };
        var sw = System.Diagnostics.Stopwatch.StartNew();

        for (int i = 0; i < 2; i++)
        {
            InterfaceMapper.SetInstance<IInputStreamProvider>(new TestInputStreamProvider(1, defs[i]));
            var pl = new NAudioPlayer();
            var opened = new ManualResetEventSlim();
            string failure = null;
            pl.MediaOpened += (s, a) => opened.Set();
            pl.MediaFailed += (s, a) => { failure = a.Reason; opened.Set(); };
            pl.MediaEnded += (s, a) => { say(string.Format("  file ended at {0} ms, error: {1}", sw.ElapsedMilliseconds, a.ErrorMessage ?? "none")); ended.Signal(); };
            long t0 = sw.ElapsedMilliseconds;
            pl.Open("File " + (char)('A' + i) + ".wav", storage.LastLogicalChannel);
            if (!opened.Wait(15000)) { say("open timed out"); return 1; }
            if (failure != null) { say("open failed: " + failure); return 1; }
            say(string.Format("File {0} opened in {1} ms (the first waits for the driver)", (char)('A' + i), sw.ElapsedMilliseconds - t0));
            pl.Play();
            players.Add(pl);
            if (i == 0) Thread.Sleep(500);
        }

        Thread.Sleep(300);
        var host = hosts.Acquire(storage.Physical[0]);
        say(string.Format("Host '{0}': format {1}, mixer inputs {2} (links per input: {3}), device in use: out1 {4}, out2 {5}",
            host.DeviceKey, host.WaveFormat, host.Mixer.Inputs.Count,
            string.Join("/", host.Mixer.Inputs.Select(x => x.LinkCount)),
            storage.Physical[0].AudioInterface.IsDeviceInUse, storage.Physical[1].AudioInterface.IsDeviceInUse));
        var second = hosts.Acquire(storage.Physical[1]);
        say("Output 2 gets the same host: " + ReferenceEquals(host, second));
        hosts.Release(second);
        hosts.Release(host);

        say("While the host is open, a second process: " + RunProbe());

        if (!ended.Wait(10000)) say("files did not end");
        foreach (var pl in players) pl.Dispose();
        // As the window reports the show's end: a file opened while no show ran holds the devices until then
        hosts.IsShowRunning = true; hosts.IsShowRunning = false;

        bool released = SpinWait.SpinUntil(() => !storage.Physical[0].AudioInterface.IsDeviceInUse, 5000);
        say(string.Format("Show not running, files ended: host closed and driver released: {0} ({1} ms)", released, sw.ElapsedMilliseconds));
        say("After the host closed, a second process: " + RunProbe());

        // The recording of the mix
        float[] s;
        lock (rec.Samples) s = rec.Samples.ToArray();
        int frames = s.Length / 2;
        say(string.Format("Recorded {0} reads, {1}..{2} samples per read, {3} frames ({4:0.00} s at {5} Hz)",
            rec.Reads, rec.MinCount, rec.MaxCount, frames, frames / (double)host.WaveFormat.SampleRate, host.WaveFormat.SampleRate));
        int first0 = -1, first1 = -1;
        for (int f = 0; f < frames; f++)
        {
            if (first0 < 0 && s[2 * f] != 0) first0 = f;
            if (first1 < 0 && s[2 * f + 1] != 0) first1 = f;
        }
        say(string.Format("Recorder clock: first read at {0} ms, first sound read at {1} ms", rec.FirstReadMs, rec.FirstSoundMs));
        say(string.Format("First non-zero frame: channel 1 at {0}, channel 2 at {1} (offset {2})", first0, first1, first1 - first0));
        var levels = new SortedDictionary<string, int>();
        for (int f = 0; f < frames; f++)
        {
            string key = string.Format("{0:0.000000e+0} / {1:0.000000e+0}", s[2 * f], s[2 * f + 1]);
            int n; levels.TryGetValue(key, out n); levels[key] = n + 1;
        }
        say("Distinct frame values (channel 1 / channel 2: frames):");
        foreach (var kv in levels.OrderByDescending(k => k.Value).Take(12)) say("  " + kv.Key + ": " + kv.Value);
        using (var csv = new StreamWriter(Path.Combine(outDir, "mix-every-100th-frame.csv")))
        {
            csv.WriteLine("frame,ch1,ch2");
            for (int f = 0; f < frames; f += 100) csv.WriteLine("{0},{1:R},{2:R}", f, s[2 * f], s[2 * f + 1]);
        }
        hosts.CloseAll();
        return 0;
    }
}
