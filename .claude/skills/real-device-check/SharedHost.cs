// Silent check of output mixer stage 2 on the real shared devices (Wave Out, DirectSound, WASAPI). Every device gets
// digital silence only: the recorder (ITestDataWriter) copies what the mixer wrote and zeroes the whole buffer before
// the device sees it, the sources are at -80 dBFS besides, and between sounds the mixer writes zeros.
// Usage: SharedHost.exe run <out-dir> <waveout|directsound|wasapi> <device: number | guid | endpoint id | default>
//        SharedHost.exe showstart <out-dir> <endpoint id A> <endpoint id B>   (WASAPI, two devices)
//        SharedHost.exe keep <out-dir> <endpoint id>
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using AudioChannelLibrary;
using AudioPlayerLibrary;
using Common;
using NAudio.Wave;
using NextPlayer;
using PlayerTests;

class Recorder : ITestDataWriter
{
    public static readonly System.Diagnostics.Stopwatch Clock = System.Diagnostics.Stopwatch.StartNew();
    public readonly List<float> Samples = new List<float>();
    public readonly List<double> ReadTimes = new List<double>();
    public readonly List<int> ReadSizes = new List<int>();
    public int Reads, MinCount = int.MaxValue, MaxCount;
    public void Write(IChannel ph, float[] buffer, int offset, int requestedCount, int producedCount)
    {
        lock (Samples)
        {
            Reads++;
            ReadTimes.Add(Clock.Elapsed.TotalMilliseconds);
            ReadSizes.Add(requestedCount);
            MinCount = Math.Min(MinCount, producedCount);
            MaxCount = Math.Max(MaxCount, producedCount);
            for (int i = 0; i < producedCount; i++) Samples.Add(buffer[offset + i]);
            for (int i = 0; i < requestedCount; i++) buffer[offset + i] = 0f;
        }
    }
}

class MessageLog : IMessageLog
{
    readonly Action<string> mSay;
    public MessageLog(Action<string> say) { mSay = say; }
    void Line(string kind, string f, object[] a) { mSay("  [" + kind + "] " + (a == null || a.Length == 0 ? f : string.Format(f, a))); }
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
    static readonly System.Diagnostics.Stopwatch sClock = System.Diagnostics.Stopwatch.StartNew();
    static Action<string> sSay;

    [STAThread]
    static int Main(string[] args)
    {
        string mode = args[0], outDir = args[1];
        Directory.CreateDirectory(outDir);
        string name = mode + (mode == "run" ? "-" + args[2] + "-" + args[3].Replace("{", "").Replace("}", "").Replace(".", "").Substring(0, Math.Min(12, args[3].Length)) : "") + ".txt";
        using (var log = new StreamWriter(Path.Combine(outDir, name)) { AutoFlush = true })
        {
            var o = TextWriter.Synchronized(log);
            sSay = s => { o.WriteLine(s); Console.WriteLine(s); };
            try
            {
                InterfaceMapper.SetInstance<IVolumeConfiguration>(new TestConfig { VolumeBlendMilliseconds = 0 });
                InterfaceMapper.SetInstance<IMessageLog>(new MessageLog(sSay));
                if (mode == "run" && args.Length > 4) WaveOutAudioInterface.BufferMilliseconds = int.Parse(args[4]);
                if (mode == "run") return Run(args[2], args[3]);
                if (mode == "showstart") return ShowStart(args[2], args[3]);
                if (mode == "keep") return Keep(args[2]);
                sSay("unknown mode"); return 2;
            }
            catch (Exception ex) { sSay("FAILED: " + ex); return 1; }
        }
    }

    static void Log(Exception ex, string m) { sSay(string.Format("  [log {0} ms] {1}{2}", sClock.ElapsedMilliseconds, m, ex == null ? "" : ": " + ex.Message)); }

    static TestAudioEnvironmentStorage CreateStorage(string type, string device, string links)
    {
        if (type == "waveout") InterfaceMapper.SetType<IAudioOutputInterface, WaveOutAudioInterface>();
        else if (type == "directsound") InterfaceMapper.SetType<IAudioOutputInterface, DirectSoundAudioInterface>();
        else InterfaceMapper.SetType<IAudioOutputInterface, WasapiAudioInterface>();
        var storage = new TestAudioEnvironmentStorage(links);
        foreach (var ph in storage.Physical)
        {
            var output = ph.AudioInterface;
            if (type == "waveout") ((WaveOutAudioInterface)output).DeviceNumber = device == "default" ? -1 : int.Parse(device);
            else if (type == "directsound") ((DirectSoundAudioInterface)output).DeviceGuid = device == "default" ? Guid.Empty : Guid.Parse(device);
            else ((WasapiAudioInterface)output).DeviceId = device;
        }
        InterfaceMapper.SetInstance<IAudioEnvironmentStorage>(storage);
        return storage;
    }

    static NAudioPlayer OpenAndPlay(string fileName, int channel, out ManualResetEventSlim ended)
    {
        var pl = new NAudioPlayer();
        var opened = new ManualResetEventSlim();
        var endedEvent = new ManualResetEventSlim();
        string failure = null;
        pl.MediaOpened += (s, a) => opened.Set();
        pl.MediaFailed += (s, a) => { failure = a.Reason; opened.Set(); };
        pl.MediaEnded += (s, a) => { sSay(string.Format("  {0} ended at {1} ms, error: {2}", fileName, sClock.ElapsedMilliseconds, a.ErrorMessage ?? "none")); endedEvent.Set(); };
        long t0 = sClock.ElapsedMilliseconds;
        pl.Open(fileName, channel);
        if (!opened.Wait(15000)) throw new TimeoutException("open timed out");
        if (failure != null) throw new InvalidOperationException("open failed: " + failure);
        sSay(string.Format("  {0} opened in {1} ms", fileName, sClock.ElapsedMilliseconds - t0));
        pl.Play();
        ended = endedEvent;
        return pl;
    }

    // One mono file (-80 dBFS, 44.1 kHz) on the device's two channels, channel 2's link 10 ms later; a second file 300 ms later
    static int Run(string type, string device)
    {
        sSay(string.Format("Process {0}-bit {1}; {2} '{3}'", IntPtr.Size * 8, Thread.CurrentThread.GetApartmentState(), type, device));
        var rec = new Recorder();
        InterfaceMapper.SetInstance<ITestDataWriter>(rec);
        var storage = CreateStorage(type, device, "1:0;1:10");
        storage.Physical[1].DeviceChannel = 2;
        var output = storage.Physical[0].AudioInterface;
        int latency = output is WaveOutAudioInterface ? WaveOutAudioInterface.BufferMilliseconds
            : output is WasapiAudioInterface ? ((WasapiAudioInterface)output).Latency : ((DirectSoundAudioInterface)output).Latency;
        sSay(string.Format("Output: Channels {0}, endpoint {1}, latency {2} ms", output.Channels, output.FindEndpointId(), latency));
        var hosts = new OutputDeviceHosts(Log);
        InterfaceMapper.SetInstance<IOutputDeviceHosts>(hosts);
        hosts.PropertyChanged += (s, a) => sSay(string.Format("  [{0} ms] {1} = {2}", sClock.ElapsedMilliseconds, a.PropertyName, hosts.IsResampling));

        InterfaceMapper.SetInstance<IInputStreamProvider>(new TestInputStreamProvider(1, "0 x 4410; 0.0001 x 22050"));
        ManualResetEventSlim ended1, ended2;
        var pl1 = OpenAndPlay("File A.wav", storage.LastLogicalChannel, out ended1);
        var host = hosts.Acquire(storage.Physical[0]);
        sSay(string.Format("Host '{0}': format {1} ({2}), device in use: {3}/{4}", host.DeviceKey, host.WaveFormat,
            host.WaveFormat is WaveFormatExtensible ? "extensible" : "plain", storage.Physical[0].AudioInterface.IsDeviceInUse, storage.Physical[1].AudioInterface.IsDeviceInUse));
        sSay(string.Format("Mixer: held reads {0}", host.Mixer.HeldReads));
        hosts.Release(host);
        Thread.Sleep(300);
        InterfaceMapper.SetInstance<IInputStreamProvider>(new TestInputStreamProvider(1, "0.0002 x 22050"));
        var pl2 = OpenAndPlay("File B.wav", storage.LastLogicalChannel, out ended2);
        if (!ended1.Wait(10000) || !ended2.Wait(10000)) sSay("files did not end");
        pl1.Dispose(); pl2.Dispose();
        // As the window reports the show's end: a file opened while no show ran holds the devices until then
        hosts.IsShowRunning = true; hosts.IsShowRunning = false;
        bool released = SpinWait.SpinUntil(() => !output.IsDeviceInUse, 5000);
        sSay(string.Format("Files ended, show not running: device released {0} at {1} ms", released, sClock.ElapsedMilliseconds));

        float[] s; lock (rec.Samples) s = rec.Samples.ToArray();
        int ch = host.WaveFormat.Channels, frames = s.Length / ch;
        double[] times; int[] sizes; lock (rec.Samples) { times = rec.ReadTimes.ToArray(); sizes = rec.ReadSizes.ToArray(); }
        var sizeMs = sizes.Select(n => Math.Round(1000.0 * n / ch / host.WaveFormat.SampleRate, 1)).Distinct().OrderBy(x => x);
        sSay(string.Format("Device reads (while a sound plays): {0}, sizes {1} ms", sizes.Length, string.Join(" / ", sizeMs)));
        int quick = 0; var gaps = new List<double>();
        for (int i = 1; i < times.Length; i++) { double g = times[i] - times[i - 1]; gaps.Add(g); if (g < 3) quick++; }
        gaps.Sort();
        if (gaps.Count > 0)
            sSay(string.Format("Read intervals: median {0:0.0} ms, min {1:0.0}, max {2:0.0}; back to back (< 3 ms): {3}; first 8 reads at {4}",
                gaps[gaps.Count / 2], gaps[0], gaps[gaps.Count - 1], quick,
                string.Join(", ", times.Take(8).Select(t => (t - times[0]).ToString("0.0")))));
        sSay(string.Format("Recorded {0} reads, {1}..{2} samples per read, {3} frames at {4} Hz, {5} channels",
            rec.Reads, rec.MinCount, rec.MaxCount, frames, host.WaveFormat.SampleRate, ch));
        int first0 = -1, first1 = -1;
        for (int f = 0; f < frames; f++)
        {
            if (first0 < 0 && s[ch * f] != 0) first0 = f;
            if (first1 < 0 && s[ch * f + 1] != 0) first1 = f;
        }
        int expected = (int)Math.Round(0.010 * host.WaveFormat.SampleRate);
        sSay(string.Format("First non-zero frame: channel 1 at {0}, channel 2 at {1}: offset {2} frames (link delay 10 ms = {3} frames)",
            first0, first1, first1 - first0, expected));
        var levels = new SortedDictionary<string, int>();
        for (int f = 0; f < frames; f++)
        {
            string key = string.Format("{0:0.000000e+0} / {1:0.000000e+0}", s[ch * f], s[ch * f + 1]);
            int n; levels.TryGetValue(key, out n); levels[key] = n + 1;
        }
        sSay("Most frequent frame values (channel 1 / channel 2: frames):");
        foreach (var kv in levels.OrderByDescending(k => k.Value).Take(8)) sSay("  " + kv.Key + ": " + kv.Value);
        hosts.CloseAll();
        return 0;
    }

    // Two WASAPI devices; the show starts: how long the first show sound on A waits for B
    static int ShowStart(string idA, string idB)
    {
        InterfaceMapper.SetInstance<ITestDataWriter>(new Recorder());
        InterfaceMapper.SetType<IAudioOutputInterface, WasapiAudioInterface>();
        var storage = new TestAudioEnvironmentStorage("1;1");
        ((WasapiAudioInterface)storage.Physical[0].AudioInterface).DeviceId = idA;
        ((WasapiAudioInterface)storage.Physical[1].AudioInterface).DeviceId = idB;
        InterfaceMapper.SetInstance<IAudioEnvironmentStorage>(storage);
        for (int round = 1; round <= 3; round++)
        {
            var hosts = new OutputDeviceHosts(Log);
            InterfaceMapper.SetInstance<IOutputDeviceHosts>(hosts);
            long t0 = sClock.ElapsedMilliseconds;
            hosts.IsShowRunning = true;
            var host = hosts.Acquire(storage.Physical[0], true);
            long t1 = sClock.ElapsedMilliseconds;
            bool bOpen = storage.Physical[1].AudioInterface.IsDeviceInUse;
            sSay(string.Format("Round {0}: show sound on A acquired after {1} ms, B open then: {2}; A format {3}", round, t1 - t0, bOpen, host.WaveFormat));
            hosts.Release(host);
            hosts.IsShowRunning = false;
            bool released = SpinWait.SpinUntil(() => !storage.Physical[0].AudioInterface.IsDeviceInUse && !storage.Physical[1].AudioInterface.IsDeviceInUse, 5000);
            sSay("  show ended: both released " + released);
            hosts.CloseAll();
        }
        return 0;
    }

    // Keep shared devices open between shows: opened by the setting, kept after a sound, renewed, closed when switched off
    static int Keep(string id)
    {
        InterfaceMapper.SetInstance<ITestDataWriter>(new Recorder());
        var storage = CreateStorage("wasapi", id, "1");
        var output = storage.Physical[0].AudioInterface;
        var hosts = new OutputDeviceHosts(Log);
        InterfaceMapper.SetInstance<IOutputDeviceHosts>(hosts);
        long t0 = sClock.ElapsedMilliseconds;
        hosts.KeepsSharedDevicesOpen = true;
        bool open = SpinWait.SpinUntil(() => output.IsDeviceInUse, 5000);
        sSay(string.Format("Kept open: {0} after {1} ms", open, sClock.ElapsedMilliseconds - t0));
        InterfaceMapper.SetInstance<IInputStreamProvider>(new TestInputStreamProvider(1, "0.0001 x 4410"));
        ManualResetEventSlim ended;
        var pl = OpenAndPlay("File K.wav", storage.LastLogicalChannel, out ended);
        ended.Wait(5000); pl.Dispose();
        Thread.Sleep(500);
        sSay("After the sound (no show): still open " + output.IsDeviceInUse);
        hosts.Refresh(true);
        Thread.Sleep(300);
        sSay("After Refresh(devices changed): open " + SpinWait.SpinUntil(() => output.IsDeviceInUse, 5000));
        hosts.KeepsSharedDevicesOpen = false;
        sSay("Switched off: released " + SpinWait.SpinUntil(() => !output.IsDeviceInUse, 5000));
        hosts.CloseAll();
        return 0;
    }
}
