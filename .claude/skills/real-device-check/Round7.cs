// Audible ASIO4ALL check of the output mixer (stages 1 and 2) on the real classes: NAudioPlayer -> OutputDeviceHosts ->
// DeviceMixer -> AsioOut. Every tone at or below -20 dBFS; the ITestDataWriter records what the mixer hands the driver
// (after the clamp, before the driver's conversion) and is the evidence.
// Usage: Round7.exe gen <dir> | analyze <wav> | item1..item6 <out-dir> <wav-dir> | probe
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
    public readonly List<float> Samples = new List<float>();
    public readonly List<double> ReadTimes = new List<double>();
    public readonly List<int> ReadStarts = new List<int>();
    public int Reads, MinCount = int.MaxValue, MaxCount;
    public float Scale = 1f;
    public float DeviceMax;
    public const float Ceiling = 0.1f;
    public int CeilingHits;
    public double FirstSoundMs = -1;

    public void Write(IChannel ph, float[] buffer, int offset, int requestedCount, int producedCount)
    {
        double now = Program.Ms;
        lock (Samples)
        {
            Reads++;
            MinCount = Math.Min(MinCount, producedCount);
            MaxCount = Math.Max(MaxCount, producedCount);
            ReadTimes.Add(now);
            ReadStarts.Add(Samples.Count);
            for (int i = 0; i < producedCount; i++)
            {
                Samples.Add(buffer[offset + i]);
                if (FirstSoundMs < 0 && buffer[offset + i] != 0) FirstSoundMs = now;
            }
            for (int i = 0; i < requestedCount; i++)
            {
                if (Scale != 1f) buffer[offset + i] *= Scale;
                // Safety net: nothing above -20 dBFS reaches the driver (the recording above is taken before this)
                if (buffer[offset + i] > Ceiling) { buffer[offset + i] = Ceiling; CeilingHits++; }
                else if (buffer[offset + i] < -Ceiling) { buffer[offset + i] = -Ceiling; CeilingHits++; }
                DeviceMax = Math.Max(DeviceMax, Math.Abs(buffer[offset + i]));
            }
        }
    }

    public float[] Take()
    {
        lock (Samples) return Samples.ToArray();
    }

    public void Clear()
    {
        lock (Samples) { Samples.Clear(); ReadTimes.Clear(); ReadStarts.Clear(); Reads = 0; MinCount = int.MaxValue; MaxCount = 0; DeviceMax = 0; FirstSoundMs = -1; }
    }
}

class MessageLog : IMessageLog
{
    public readonly List<string> Lines = new List<string>();
    void Line(string kind, string f, object[] a)
    {
        string s = "  [" + kind + " " + Program.Ms.ToString("0") + " ms] " + (a == null || a.Length == 0 ? f : string.Format(f, a));
        lock (Lines) Lines.Add(s);
        Program.Say(s);
    }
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

class Player
{
    public NAudioPlayer P = new NAudioPlayer();
    public ManualResetEventSlim Opened = new ManualResetEventSlim(), Ended = new ManualResetEventSlim();
    public string Failure, EndError;
    public double OpenCalled, OpenedAt, PlayCalled, EndedAt;
    public string Name;

    public Player(string name)
    {
        Name = name;
        P.MediaOpened += (s, a) => { OpenedAt = Program.Ms; Opened.Set(); };
        P.MediaFailed += (s, a) => { Failure = a.Reason; Opened.Set(); };
        P.MediaEnded += (s, a) => { EndedAt = Program.Ms; EndError = a.ErrorMessage; Program.Say(string.Format("  {0} ended at {1:0} ms, error: {2}", Name, EndedAt, EndError ?? "none")); Ended.Set(); };
    }

    public void Open(string file, int logical)
    {
        OpenCalled = Program.Ms;
        P.Open(file, logical);
        if (!Opened.Wait(15000)) throw new TimeoutException(Name + ": open timed out");
        if (Failure != null) throw new InvalidOperationException(Name + ": open failed: " + Failure);
        Program.Say(string.Format("  {0} opened in {1:0} ms", Name, OpenedAt - OpenCalled));
    }

    public void Play() { PlayCalled = Program.Ms; P.Play(); }
}

static class Program
{
    const string Driver = "ASIO4ALL v2";
    static readonly System.Diagnostics.Stopwatch sClock = System.Diagnostics.Stopwatch.StartNew();
    public static double Ms { get { return sClock.Elapsed.TotalMilliseconds; } }
    static TextWriter sOut;
    public static void Say(string s) { lock (sClock) { if (sOut != null) sOut.WriteLine(s); Console.WriteLine(s); } }

    static Recorder sRec;
    static MessageLog sLog;
    static OutputDeviceHosts sHosts;
    static string sWavDir;
    static bool sAllTonesOnly;

    [STAThread]
    static int Main(string[] args)
    {
        // The test storage parses "0.2" with the current culture: a comma culture would read 2
        System.Globalization.CultureInfo.DefaultThreadCurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
        string mode = args[0];
        if (mode == "probe") return Probe();
        if (mode == "gen") return Gen(args[1]);
        if (mode == "analyze") return Analyze(args[1]);
        if (mode == "tonecsv") return ToneCsv(args[1], int.Parse(args[2]));
        if (mode == "blockcsv") return BlockCsv(args[1], args[2], double.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture), int.Parse(args[4]), args[5]);
        if (mode == "regcsv") return RegCsv(args[1], args[2], double.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture), int.Parse(args[4]),
            args.Length > 6 ? int.Parse(args[5]) : -1, args.Length > 6 ? int.Parse(args[6]) : -1);
        string outDir = args[1];
        sWavDir = args[2];
        sAllTonesOnly = args.Length > 3 && args[3] == "alltones";
        Directory.CreateDirectory(outDir);
        using (var log = new StreamWriter(Path.Combine(outDir, mode + (sAllTonesOnly ? "-alltones" : "") + ".txt")) { AutoFlush = true })
        {
            sOut = TextWriter.Synchronized(log);
            try
            {
                Say(string.Format("{0}: process {1}-bit {2}, {3:yyyy-MM-dd HH:mm:ss}", mode, IntPtr.Size * 8, Thread.CurrentThread.GetApartmentState(), DateTime.Now));
                Setup();
                int rc;
                switch (mode)
                {
                    case "item1": rc = Item1(outDir); break;
                    case "item2": rc = Item2(outDir); break;
                    case "item3": rc = Item3(outDir); break;
                    case "item4": rc = Item4(outDir); break;
                    case "item5": rc = Item5(outDir); break;
                    case "item6": rc = Item6(outDir); break;
                    default: Say("unknown mode"); rc = 2; break;
                }
                if (sHosts != null) sHosts.CloseAll();
                return rc;
            }
            catch (Exception ex) { Say("FAILED: " + ex); return 1; }
        }
    }

    // ---------------------------------------------------------------- setup

    static void Setup()
    {
        // Production values of the blend and the stop fade
        InterfaceMapper.SetInstance<IVolumeConfiguration>(new TestConfig { VolumeBlendMilliseconds = 30, StopFadeMilliseconds = 20, EffectStepMilliseconds = 100 });
        sLog = new MessageLog();
        InterfaceMapper.SetInstance<IMessageLog>(sLog);
        sRec = new Recorder();
        InterfaceMapper.SetInstance<ITestDataWriter>(sRec);
        InterfaceMapper.SetInstance<IInputStreamProvider>(FileCache.Instance);
        InterfaceMapper.SetType<IAudioOutputInterface, AsioAudioInterface>();
    }

    static TestAudioEnvironmentStorage CreateStorage(string def)
    {
        var storage = new TestAudioEnvironmentStorage(def);
        int i = 0;
        foreach (var ph in storage.Physical)
        {
            var asio = (AsioAudioInterface)ph.AudioInterface;
            asio.DriverName = Driver;
            asio.Channels = 2;
            ph.DeviceChannel = 1 + (i++ % 2);
        }
        InterfaceMapper.SetInstance<IAudioEnvironmentStorage>(storage);
        sHosts = new OutputDeviceHosts((ex, m) => Say(string.Format("  [log {0:0} ms] {1}{2}", Ms, m, ex == null ? "" : ": " + ex.Message)));
        InterfaceMapper.SetInstance<IOutputDeviceHosts>(sHosts);
        return storage;
    }

    static OutputDeviceHost PeekHost(TestAudioEnvironmentStorage storage)
    {
        var host = sHosts.Acquire(storage.Physical[0]);
        sHosts.Release(host);
        return host;
    }

    static string W(string name) { return Path.Combine(sWavDir, name); }

    static void DriverInfo(OutputDeviceHost host)
    {
        Say(string.Format("Host '{0}': {1}, {2} frames per read (recorder {3}..{4} samples); largest sample to the driver {5:0.000000}, ceiling hits {6}",
            host.DeviceKey, host.WaveFormat, sRec.MaxCount / Math.Max(1, host.WaveFormat.Channels), sRec.MinCount, sRec.MaxCount, sRec.DeviceMax, sRec.CeilingHits));
    }

    // ---------------------------------------------------------------- items

    // 1. Two tones of two players on the driver's two channels; then one stereo file with the same tones through two links
    static int Item1(string outDir)
    {
        var storage = CreateStorage("1:0:+,+-;1:0:-,-+");
        var lnk = new AudioChannelLink { Logical = 2, Physical = storage.Physical[1].Channel };
        storage.Links.Add(lnk);
        lnk.AfterLoad();
        Say("Outputs: 1 = ASIO ch 1 (logical 1), 2 = ASIO ch 2 (logical 2; logical 1 mono not ticked there)");

        var a = new Player("A 500 Hz 0.1");
        var b = new Player("B 750 Hz 0.05");
        a.Open(W("tone500.wav"), 1);
        b.Open(W("tone750.wav"), 2);
        a.Play(); b.Play();
        Say(string.Format("  Play A at {0:0.0} ms, Play B at {1:0.0} ms", a.PlayCalled, b.PlayCalled));
        a.Ended.Wait(10000); b.Ended.Wait(10000);
        var host = PeekHost(storage);
        DriverInfo(host);
        a.P.Dispose(); b.P.Dispose();
        var s = sRec.Take();
        Say("1a. Two players, two channels:");
        ReportTwoTones(s, host.WaveFormat.SampleRate, 500, 0.1, 750, 0.05);
        Csv(Path.Combine(outDir, "item1a.csv"), s, 2, 10);
        Thread.Sleep(300);

        sRec.Clear();
        var c = new Player("C stereo 500/750");
        c.Open(W("stereo500-750.wav"), 1);
        c.Play();
        c.Ended.Wait(10000);
        c.P.Dispose();
        s = sRec.Take();
        Say("1b. One stereo file, two links (L -> ch 1, R -> ch 2):");
        ReportTwoTones(s, host.WaveFormat.SampleRate, 500, 0.1, 750, 0.05);
        Csv(Path.Combine(outDir, "item1b.csv"), s, 2, 10);
        WaitReleased(storage);
        return 0;
    }

    static void ReportTwoTones(float[] s, int fs, double f1, double a1, double f2, double a2)
    {
        var c1 = Ch(s, 2, 0); var c2 = Ch(s, 2, 1);
        int n1 = FirstNonZero(c1), n2 = FirstNonZero(c2);
        Say(string.Format("   recorded {0} frames; first non-zero frame: ch 1 at {1}, ch 2 at {2} (offset {3} frames)", c1.Length, n1, n2, n2 - n1));
        Say(string.Format("   peak: ch 1 {0:0.000000} (expected <= {1}), ch 2 {2:0.000000} (expected <= {3})", MaxAbs(c1), a1, MaxAbs(c2), a2));
        int st1 = n1 + fs / 10, st2 = n2 + fs / 10, len = fs / 2;
        Say("   ch 1: " + Tone(c1, st1, len, fs, f1, a1) + "; other tone in ch 1: " + Fit(c1, st1, len, fs, f2).Item1.ToString("0.000000"));
        Say("   ch 2: " + Tone(c2, st2, len, fs, f2, a2) + "; other tone in ch 2: " + Fit(c2, st2, len, fs, f1).Item1.ToString("0.000000"));
    }

    // 2. A 48 kHz file on the driver (44.1 kHz expected): High, then Fast
    static int Item2(string outDir)
    {
        var storage = CreateStorage("1;1");
        sHosts.PropertyChanged += (o, e) => Say(string.Format("  [{0:0} ms] {1}: IsResampling {2}", Ms, e.PropertyName, sHosts.IsResampling));
        foreach (var q in new[] { ResamplingQualities.High, ResamplingQualities.Fast })
        {
            OutputDeviceHosts.ResamplingQuality = q;
            sRec.Clear();
            var p = new Player("sweep 48 kHz " + q);
            p.Open(W("sweep48k.wav"), 1);
            var host = PeekHost(storage);
            var input = host.Mixer.Inputs.FirstOrDefault();
            Say(string.Format("  driver rate {0} Hz; input resampled from {1} to {2} Hz", host.WaveFormat.SampleRate, input == null ? -1 : input.ResampledRate, input == null ? -1 : input.DeviceRate));
            p.Play();
            p.Ended.Wait(10000);
            DriverInfo(host);
            p.P.Dispose();
            var s = sRec.Take();
            int fs = host.WaveFormat.SampleRate;
            var c1 = Ch(s, 2, 0); var c2 = Ch(s, 2, 1);
            Say(string.Format("2. {0}: recorded {1} frames ({2:0.000} s; source 2.250 s); peak ch 1 {3:0.000000}, ch 2 {4:0.000000}", q, c1.Length, c1.Length / (double)fs, MaxAbs(c1), MaxAbs(c2)));
            double[] freqs = { 1000, 10000, 16000 };
            for (int k = 0; k < 3; k++)
            {
                int st = (int)((k * 0.75 + 0.1) * fs), len = fs / 2;
                Say(string.Format("   {0,5} Hz: ch 1 {1}", freqs[k], Tone(c1, st, len, fs, freqs[k], 0.1)));
                Say(string.Format("   {0,5} Hz: ch 2 {1}", freqs[k], Tone(c2, st, len, fs, freqs[k], 0.1)));
            }
            Csv(Path.Combine(outDir, "item2-" + q + ".csv"), s, 2, 1);
            Thread.Sleep(500);
        }
        WaitReleased(storage);
        return 0;
    }

    // 3. Start, pause, resume, stop of a 1 kHz cosine that begins at its crest
    static int Item3(string outDir)
    {
        var storage = CreateStorage("1;1");
        var p = new Player("cos 1 kHz 0.1");
        p.Open(W("cos1k.wav"), 1);
        p.Play();
        Thread.Sleep(1000);
        double tPause = Ms; p.P.Pause();
        Thread.Sleep(800);
        double tResume = Ms; p.P.Play();
        Thread.Sleep(1000);
        double tStop = Ms; p.P.Stop();
        p.Ended.Wait(5000);
        Say(string.Format("  calls: play {0:0}, pause {1:0}, resume {2:0}, stop {3:0}, ended {4:0} ms", p.PlayCalled, tPause, tResume, tStop, p.EndedAt));
        var host = PeekHost(storage);
        DriverInfo(host);
        p.P.Dispose();
        var s = sRec.Take();
        int fs = host.WaveFormat.SampleRate;
        Csv(Path.Combine(outDir, "item3.csv"), s, 2, 1);
        for (int ch = 0; ch < 2; ch++)
        {
            var x = Ch(s, 2, ch);
            double toneStep = 2 * Math.PI * 1000 / fs * 0.1, toneStep2 = Math.Pow(2 * Math.PI * 1000 / fs, 2) * 0.1;
            // Transitions from the 1 ms envelope: sounding = envelope above half the amplitude
            var env = Envelope(x, fs / 1000);
            var edges = new List<Tuple<int, string>>();
            bool on = false;
            for (int k = 0; k < env.Length; k++)
            {
                bool now = env[k] > 0.05;
                if (now != on) { edges.Add(Tuple.Create(k * (fs / 1000), now ? "up" : "down")); on = now; }
            }
            Say(string.Format("3. ch {0}: {1} frames, peak {2:0.000000}; the tone's own largest step {3:0.000000} (theory {4:0.000000}), second difference {5:0.000000}",
                ch + 1, x.Length, MaxAbs(x), MaxStep(x, fs / 5, fs / 2), toneStep, toneStep2));
            Say("   first samples: " + string.Join(" ", x.Take(6).Select(v => v.ToString("0.000000"))) + " (the file starts at +0.1)");
            string[] names = { "start", "pause", "resume", "stop" };
            int idx = 0;
            foreach (var e in edges)
            {
                int from = Math.Max(1, e.Item1 - fs / 20), to = Math.Min(x.Length - 1, e.Item1 + fs / 20);
                double step = MaxStep(x, from, to - from), step2 = MaxStep2(x, from, to - from);
                // Fade length: from the last full-amplitude ms to the first silent ms (or back)
                Say(string.Format("   {0,-6} at frame {1,6} ({2,7:0.0} ms): largest step {3:0.000000} = {4:0.000} x the tone's, second difference {5:0.000000} = {6:0.000} x; fade {7}",
                    idx < names.Length ? names[idx] : e.Item2, e.Item1, e.Item1 * 1000.0 / fs, step, step / toneStep, step2, step2 / toneStep2, FadeLength(env, e.Item1 / (fs / 1000), e.Item2 == "up")));
                idx++;
            }
            Say(string.Format("   pause gap (silent frames between fade-out and fade-in): {0}", SilentRun(x, edges)));
        }
        WaitReleased(storage);
        return 0;
    }

    // 4. Multichannel files with per-output ticks; gains measured against the law
    static int Item4(string outDir)
    {
        // Link volume 0.2 on both; output 1: 3ch ticks 1,2,3 at -1 / 4ch ticks 1..4 at 0.3; output 2: 3ch 2,3 at 0 / 4ch 1,4 at 0.5
        // Tones peak at 0.25 in the files: at most 0.25 x 0.2 x 1.97 = 0.099 on output 1 with all four tones
        const double linkVolume = 0.2;
        var storage = CreateStorage("0.2:0:+,++,+++|-1,++++|0.3;0.2:0:+,++,-++|0,+--+|0.5");
        foreach (var l in storage.Links)
        {
            Say(string.Format("  link -> output {0}: volume {1}, mappings {2}", l.Physical, l.Volume,
                string.Join(" ", l.MappingCollection.Select(m => m.NofChannels + ":" + string.Join("", m.MappingList.Select(i => i.IsSet ? "+" : "-")) + "|" + m.Panning))));
            if (Math.Abs(l.Volume - linkVolume) > 1e-6) throw new InvalidOperationException("link volume not as planned: not playing");
        }
        var files = new[] {
            Tuple.Create("Channels 3.wav", 3, new[] { "+++|-1", "-++|0" }),
            Tuple.Create("Channels 4.wav", 4, new[] { "++++|0.3", "+--+|0.5" }) };
        foreach (var f in files)
        {
            string path = Path.Combine(sWavDir, f.Item1);   // not written by gen: copy them into the wav folder
            var src = ReadWav(path);
            int nch = f.Item2, fs = 44100;
            var sections = FindSections(src, nch, fs);
            Say(string.Format("4. {0}: sections (file seconds): {1}", f.Item1, string.Join(", ", sections.Select(x => x.Item1 + "@" + x.Item2.ToString("0.00")))));
            var expected = new double[2, nch];
            for (int o = 0; o < 2; o++)
            {
                var law = Law(f.Item3[o]);
                for (int c = 0; c < nch; c++) expected[o, c] = linkVolume * law[c];
            }
            var measured = new double[2, nch];
            var together = new double[2, nch];
            foreach (var sec in sections.Where(x => !sAllTonesOnly || x.Item1 == 0))
            {
                int c = Math.Max(0, sec.Item1 - 1);
                sRec.Clear();
                var p = new Player(f.Item1 + (sec.Item1 == 0 ? " all tones" : " channel " + sec.Item1));
                p.Open(path, 1);
                var start = TimeSpan.FromSeconds(sec.Item2);
                p.P.Position = start;
                p.Play();
                Thread.Sleep(1000);
                p.P.Stop();
                p.Ended.Wait(3000);
                p.P.Dispose();
                var s = sRec.Take();
                var y1 = Ch(s, 2, 0); var y2 = Ch(s, 2, 1);
                // The recording starts at the seek position: align by correlation with the file's channel
                var xc = ChD(src, nch, c);
                int startFrame = (int)Math.Round(start.TotalSeconds * fs);
                // Steady tones correlate at many lags: the all-tones section is searched only next to the seek
                int best = Align(y1, y2, xc, startFrame, sec.Item1 == 0 ? 3 : 3000);
                Csv(Path.Combine(outDir, "item4-" + nch + "ch-section" + sec.Item1 + ".csv"), s, 2, 1);
                int from = fs / 10, len = Math.Min(y1.Length, fs) - from - fs / 20;
                for (int o = 0; o < 2; o++)
                {
                    var y = o == 0 ? y1 : y2;
                    var g = Regress(y, from, len, src, nch, best);
                    for (int k = 0; k < nch; k++) if (sec.Item1 == 0) together[o, k] = g[k]; else if (k == c) measured[o, k] = g[k];
                    Say(string.Format("   {0} from {1:0.00} s ({2} frames recorded, offset to the seek {3} frames): output {4} gains per file channel {5}; peak {6:0.0000}",
                        sec.Item1 == 0 ? "all tones" : "channel " + sec.Item1, sec.Item2, y.Length, best - startFrame, o + 1, string.Join(" ", g.Select(v => v.ToString("0.00000"))), MaxAbs(y)));
                }
                Thread.Sleep(200);
            }
            Say(string.Format("   file channel | output 1: alone / together / law ({0} x law) | output 2: alone / together / law", linkVolume));
            for (int c = 0; c < nch; c++)
                Say(string.Format("   {0,12} | {1:0.00000} / {2:0.00000} / {3:0.00000} ({4}) | {5:0.00000} / {6:0.00000} / {7:0.00000} ({8})", c + 1,
                    measured[0, c], together[0, c], expected[0, c], Db(measured[0, c], expected[0, c]),
                    measured[1, c], together[1, c], expected[1, c], Db(measured[1, c], expected[1, c])));
        }
        WaitReleased(storage);
        return 0;
    }

    // 5. Two loud tones summed on one channel: the mixer counts the overs; the recorder attenuates by 20 dB after the count
    static int Item5(string outDir)
    {
        var storage = CreateStorage("1");
        sRec.Scale = 0.1f;
        sHosts.IsShowRunning = true;
        sHosts.PropertyChanged += (o, e) => Say(string.Format("  [{0:0} ms] {1} changed: {2}", Ms, e.PropertyName,
            string.Join("; ", sHosts.ClippedOutputs.Select(c => c.Output.Channel + " '" + c.Output.Description + "': " + c.ItemText))));
        var a = new Player("Loud A 300 Hz 0.6");
        var b = new Player("Loud B 410 Hz 0.6");
        a.P.PlaybackInfo.ActionName = "Loud A";
        b.P.PlaybackInfo.ActionName = "Loud B";
        a.Open(W("loud300.wav"), 1);
        b.Open(W("loud410.wav"), 1);
        a.Play(); b.Play();
        a.Ended.Wait(5000); b.Ended.Wait(5000);
        Thread.Sleep(1200);
        var host = PeekHost(storage);
        DriverInfo(host);
        var meter = storage.Physical[0].LevelMeter;
        Say(string.Format("5. meter: ClippedSamples {0}, IsClipped {1}; ClippedOutputs: {2}", meter.ClippedSamples, meter.IsClipped,
            string.Join("; ", sHosts.ClippedOutputs.Select(c => c.Output.Channel + ": " + c.ItemText))));
        var s = sRec.Take();
        var c1 = Ch(s, 1, 0);
        int atFull = c1.Count(v => Math.Abs(v) >= 1f);
        Say(string.Format("   mix as recorded (after the clamp, before the 0.1 attenuation): peak {0:0.000000}, samples at full scale {1}; largest sample the driver got {2:0.000000} ({3:0.0} dBFS)",
            MaxAbs(c1), atFull, sRec.DeviceMax, 20 * Math.Log10(sRec.DeviceMax)));
        a.P.Dispose(); b.P.Dispose();
        sHosts.IsShowRunning = false;
        Say("   after the show end: ClippedOutputs " + sHosts.ClippedOutputs.Count + ", ClippedSamples " + meter.ClippedSamples);
        WaitReleased(storage);
        return 0;
    }

    // 6. First-sound delay: fresh open, after a reset-like close, and with the show start opening the driver first
    static int Item6(string outDir)
    {
        var storage = CreateStorage("1;1");
        var output = storage.Physical[0].AudioInterface;
        for (int round = 1; round <= 3; round++)
        {
            sRec.Clear();
            string how = round == 3 ? "show start opened the driver 2 s before" : round == 1 ? "fresh process, driver closed" : "after a reset (driver closed again)";
            if (round == 3)
            {
                double t = Ms;
                sHosts.IsShowRunning = true;
                bool open = SpinWait.SpinUntil(() => output.IsDeviceInUse, 5000);
                Say(string.Format("  show start: driver open {0} after {1:0} ms", open, Ms - t));
                Thread.Sleep(2000);
            }
            var p = new Player("short 1 kHz 0.03 #" + round);
            p.P.PlaybackInfo.ActionName = "Short";
            p.Open(W("short1k.wav"), 1);
            p.Play();
            if (round != 3) sHosts.IsShowRunning = true;   // the window reports the show after the start
            p.Ended.Wait(10000);
            var host = PeekHost(storage);
            Say(string.Format("6. round {0} ({1}): Open -> MediaOpened {2:0} ms, Play -> first sound read {3:0} ms, Open -> first sound read {4:0} ms; read {5} frames = {6:0.0} ms at {7} Hz",
                round, how, p.OpenedAt - p.OpenCalled, sRec.FirstSoundMs - p.PlayCalled, sRec.FirstSoundMs - p.OpenCalled,
                sRec.MaxCount / 2, sRec.MaxCount / 2 * 1000.0 / host.WaveFormat.SampleRate, host.WaveFormat.SampleRate));
            p.P.Dispose();
            Thread.Sleep(200);
            double tr = Ms;
            sHosts.IsShowRunning = false;   // reset
            bool released = SpinWait.SpinUntil(() => !output.IsDeviceInUse, 5000);
            Say(string.Format("   reset: driver released {0} after {1:0} ms; DeviceSampleRate {2}; second process: {3}", released, Ms - tr, output.DeviceSampleRate, RunProbe()));
            Thread.Sleep(500);
        }
        return 0;
    }

    // ---------------------------------------------------------------- analysis

    static float[] Ch(float[] s, int nch, int c)
    {
        var r = new float[s.Length / nch];
        for (int i = 0; i < r.Length; i++) r[i] = s[i * nch + c];
        return r;
    }

    static double[] ChD(float[] s, int nch, int c)
    {
        var r = new double[s.Length / nch];
        for (int i = 0; i < r.Length; i++) r[i] = s[i * nch + c];
        return r;
    }

    static int FirstNonZero(float[] x) { for (int i = 0; i < x.Length; i++) if (x[i] != 0) return i; return -1; }

    static double MaxAbs(float[] x) { double m = 0; foreach (var v in x) m = Math.Max(m, Math.Abs(v)); return m; }

    static double MaxStep(float[] x, int from, int len)
    {
        double m = 0;
        for (int i = Math.Max(1, from); i < Math.Min(x.Length, from + len); i++) m = Math.Max(m, Math.Abs(x[i] - x[i - 1]));
        return m;
    }

    static double MaxStep2(float[] x, int from, int len)
    {
        double m = 0;
        for (int i = Math.Max(1, from); i < Math.Min(x.Length - 1, from + len); i++) m = Math.Max(m, Math.Abs(x[i + 1] - 2.0 * x[i] + x[i - 1]));
        return m;
    }

    static double[] Envelope(float[] x, int win)
    {
        var e = new double[x.Length / win];
        for (int k = 0; k < e.Length; k++) { double m = 0; for (int i = 0; i < win; i++) m = Math.Max(m, Math.Abs(x[k * win + i])); e[k] = m; }
        return e;
    }

    static string FadeLength(double[] env, int k, bool up)
    {
        // ms from the last envelope below 0.005 to the first at >= 0.095 (up), or the other way (down)
        int a = k, b = k;
        if (up) { while (a > 0 && env[a] > 0.005) a--; while (b < env.Length - 1 && env[b] < 0.095) b++; }
        else { while (a > 0 && env[a] < 0.095) a--; while (b < env.Length - 1 && env[b] > 0.005) b++; }
        return (b - a) + " ms (1 ms envelope)";
    }

    static string SilentRun(float[] x, List<Tuple<int, string>> edges)
    {
        if (edges.Count < 3) return "n/a";
        int z = 0;
        for (int i = edges[1].Item1; i < edges[2].Item1; i++) if (x[i] == 0) z++;
        return z + " exact zeros between pause and resume";
    }

    // Least-squares sine at frequency f: amplitude, residual rms
    static Tuple<double, double> Fit(float[] x, int st, int len, int fs, double f)
    {
        double ss = 0, sc = 0, cc = 0, ys = 0, yc = 0, w = 2 * Math.PI * f / fs;
        for (int i = st; i < st + len && i < x.Length; i++)
        {
            double s = Math.Sin(w * i), c = Math.Cos(w * i);
            ss += s * s; cc += c * c; sc += s * c; ys += x[i] * s; yc += x[i] * c;
        }
        double det = ss * cc - sc * sc;
        double a = (ys * cc - yc * sc) / det, b = (yc * ss - ys * sc) / det;
        double res = 0; int n = 0;
        for (int i = st; i < st + len && i < x.Length; i++) { double d = x[i] - a * Math.Sin(w * i) - b * Math.Cos(w * i); res += d * d; n++; }
        return Tuple.Create(Math.Sqrt(a * a + b * b), Math.Sqrt(res / Math.Max(1, n)));
    }

    static double ZeroCrossFreq(float[] x, int st, int len, int fs)
    {
        double first = -1, last = -1; int n = 0;
        for (int i = st + 1; i < st + len && i < x.Length; i++)
        {
            if (x[i - 1] < 0 && x[i] >= 0)
            {
                double t = i - 1 + x[i - 1] / (x[i - 1] - x[i]);
                if (first < 0) first = t; else n++;
                last = t;
            }
        }
        return n > 0 ? n * fs / (last - first) : 0;
    }

    // Frequency: the least-squares sine of largest amplitude within +-2 Hz of the nominal (0.01 Hz grid, then 0.0005);
    // amplitude and residual at that frequency
    static string Tone(float[] x, int st, int len, int fs, double f, double expectedAmp)
    {
        double best = f, bestAmp = -1;
        for (double t = f - 2; t <= f + 2; t += 0.01) { double a = Fit(x, st, len, fs, t).Item1; if (a > bestAmp) { bestAmp = a; best = t; } }
        double c0 = best;
        for (double t = c0 - 0.01; t <= c0 + 0.01; t += 0.0005) { double a = Fit(x, st, len, fs, t).Item1; if (a > bestAmp) { bestAmp = a; best = t; } }
        // Amplitude and residual at the nominal frequency when the found one is within 0.002 Hz of it (the grid's limit)
        var fit = Fit(x, st, len, fs, Math.Abs(best - f) <= 0.002 ? f : best);
        return string.Format("frequency {0:0.000} Hz ({1:+0.0000;-0.0000} %), amplitude {2:0.000000} ({3:+0.000;-0.000} dB vs {4}), residual {5:0.0} dB below the tone",
            best, (best / f - 1) * 100, fit.Item1, 20 * Math.Log10(fit.Item1 / expectedAmp), expectedAmp, 20 * Math.Log10(fit.Item1 / Math.Sqrt(2) / Math.Max(1e-12, fit.Item2)));
    }


    // Offline: gains of an item 4 recording; the lag with the smallest residual of the full model within +-range frames
    static int RegCsv(string csv, string wav, double startSec, int range, int fromFrame = -1, int toFrame = -1)
    {
        var rows = File.ReadAllLines(csv).Skip(1).Select(l => l.Split(',')).ToArray();
        var ys = new[] { 1, 2 }.Select(k => rows.Select(r => float.Parse(r[k], System.Globalization.CultureInfo.InvariantCulture)).ToArray()).ToArray();
        var src = ReadWav(wav);
        int nch, fs;
        using (var r = new WaveFileReader(wav)) { nch = r.WaveFormat.Channels; fs = r.WaveFormat.SampleRate; }
        int guess = (int)Math.Round(startSec * fs), from = fs / 20, len = Math.Min(ys[0].Length, fs) - from - fs / 50;
        if (fromFrame >= 0) { from = fromFrame; len = toFrame - fromFrame; }
        Console.WriteLine("{0}: {1} frames, fitted over {2}..{3}", Path.GetFileName(csv), ys[0].Length, from, from + len);
        for (int o = 0; o < 2; o++)
        {
            double bestRes = double.MaxValue; int bestOff = guess; double[] bestG = null;
            for (int off = guess - range; off <= guess + range; off++)
            {
                var g = Regress(ys[o], from, len, src, nch, off);
                double res = 0, tot = 0;
                for (int i = from; i < from + len; i++) { double p = 0; for (int c = 0; c < nch; c++) p += g[c] * src[(off + i) * nch + c]; res += (ys[o][i] - p) * (ys[o][i] - p); tot += ys[o][i] * ys[o][i]; }
                if (res < bestRes) { bestRes = res; bestOff = off; bestG = g; }
                if (off == guess + range) Console.WriteLine("   output {0}: lag {1} frames from the seek, residual {2:0.0} dB below the signal, gains {3}", o + 1, bestOff - guess,
                    10 * Math.Log10(tot / Math.Max(1e-20, bestRes)), string.Join(" ", bestG.Select(v => v.ToString("0.00000"))));
            }
        }
        return 0;
    }


    // Offline: per block of 512 frames the lag (+-range) with the smallest residual for given gains of output 1
    static int BlockCsv(string csv, string wav, double startSec, int range, string gainList)
    {
        var rows = File.ReadAllLines(csv).Skip(1).Select(l => l.Split(',')).ToArray();
        var y = rows.Select(r => float.Parse(r[1], System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        var g = gainList.Split('/').Select(v => double.Parse(v, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        var src = ReadWav(wav);
        int nch = g.Length, fs = 44100, guess = (int)Math.Round(startSec * fs);
        for (int b = 0; b * 512 < y.Length; b++)
        {
            double bestRes = double.MaxValue, tot = 0; int bestOff = 0;
            for (int off = -range; off <= range; off++)
            {
                double res = 0; tot = 0;
                for (int i = b * 512; i < Math.Min(y.Length, b * 512 + 512); i++)
                {
                    int fi = guess + off + i; if (fi < 0 || fi * nch + nch > src.Length) continue;
                    double p = 0; for (int c = 0; c < nch; c++) p += g[c] * src[fi * nch + c];
                    res += (y[i] - p) * (y[i] - p); tot += y[i] * y[i];
                }
                if (res < bestRes) { bestRes = res; bestOff = off; }
            }
            Console.WriteLine("block {0,3} (frames {1,6}..): lag {2,6}, residual {3,6:0.0} dB below, block peak {4:0.0000}", b, b * 512, bestOff, 10 * Math.Log10(tot / Math.Max(1e-20, bestRes)),
                y.Skip(b * 512).Take(512).Max(v => Math.Abs(v)));
        }
        return 0;
    }


    // Offline: tones of an item 2 recording (CSV of every frame)
    static int ToneCsv(string csv, int fs)
    {
        var rows = File.ReadAllLines(csv).Skip(1).Select(l => l.Split(',')).ToArray();
        var c1 = rows.Select(r => float.Parse(r[1], System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        var c2 = rows.Select(r => float.Parse(r[2], System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        Console.WriteLine("{0}: {1} frames ({2:0.000} s; source 2.250 s); peak ch 1 {3:0.000000}, ch 2 {4:0.000000}", Path.GetFileName(csv), c1.Length, c1.Length / (double)fs, MaxAbs(c1), MaxAbs(c2));
        double[] freqs = { 1000, 10000, 16000 };
        for (int k = 0; k < 3; k++)
        {
            int st = (int)((k * 0.75 + 0.1) * fs), len = fs / 2;
            Console.WriteLine("   {0,5} Hz: ch 1 {1}", freqs[k], Tone(c1, st, len, fs, freqs[k], 0.1));
            Console.WriteLine("   {0,5} Hz: ch 2 {1}", freqs[k], Tone(c2, st, len, fs, freqs[k], 0.1));
            // Content at the alias frequency of a 48 -> 44.1 kHz conversion that did not filter (48000 - f mirrored at 44100)
            double alias = Math.Abs(44100 - (48000 - freqs[k]));
            if (alias > 20 && alias < 22050) Console.WriteLine("            alias at {0:0} Hz: {1:0.0000000}", alias, Fit(c1, st, len, fs, alias).Item1);
        }
        return 0;
    }

    static string Db(double m, double e)
    {
        if (e == 0) return m < 1e-4 ? "silent, ok" : "LEAK";
        return (20 * Math.Log10(Math.Abs(m) / e)).ToString("+0.00;-0.00") + " dB";
    }

    // The link law: T ticks evenly from -1 to +1 in tick order, d = |place - b| / 2, g = sqrt(1 - d) / sqrt(sum(1 - d))
    static double[] Law(string mapping)
    {
        var parts = mapping.Split('|');
        double b = double.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture);
        var ticks = parts[0].Select((ch, i) => new { ch, i }).Where(t => t.ch == '+').Select(t => t.i).ToList();
        var g = new double[parts[0].Length];
        int T = ticks.Count;
        if (T == 1) { g[ticks[0]] = 1; return g; }
        var w = ticks.Select((c, k) => 1 - Math.Abs((-1 + 2.0 * k / (T - 1)) - b) / 2).ToList();
        double sum = w.Sum();
        for (int k = 0; k < T; k++) g[ticks[k]] = Math.Sqrt(w[k] / sum);
        return g;
    }

    static float[] ReadWav(string path)
    {
        using (var r = new WaveFileReader(path))
        {
            var sp = r.ToSampleProvider();
            var all = new List<float>();
            var buf = new float[r.WaveFormat.SampleRate * r.WaveFormat.Channels];
            int n;
            while ((n = sp.Read(buf, 0, buf.Length)) > 0) all.AddRange(buf.Take(n));
            return all.ToArray();
        }
    }

    // Tone sections of the file: the first 100 ms window where one channel alone (1..n) or all (0) hold a steady tone
    // (rms above 0.15; the voices stay below), plus 100 ms
    static List<Tuple<int, double>> FindSections(float[] s, int nch, int fs)
    {
        var res = new List<Tuple<int, double>>();
        int win = fs / 10;
        for (int k = 0; k < s.Length / nch / win; k++)
        {
            var rms = new double[nch];
            for (int i = 0; i < win; i++) for (int c = 0; c < nch; c++) { double v = s[(k * win + i) * nch + c]; rms[c] += v * v; }
            var on = Enumerable.Range(0, nch).Where(c => Math.Sqrt(rms[c] / win) > 0.15).ToList();
            int state = on.Count == 1 ? on[0] + 1 : on.Count == nch ? 0 : -1;
            if (state != -1 && !res.Any(r => r.Item1 == state)) res.Add(Tuple.Create(state, k * 0.1 + 0.1));
        }
        return res;
    }

    // The file frame at which the recording starts: best correlation of the louder output with the file's channel
    static int Align(float[] y1, float[] y2, double[] xc, int guess, int range)
    {
        var y = MaxAbs(y1) >= MaxAbs(y2) ? y1 : y2;
        int n = Math.Min(y.Length, 44100) - 4410;
        double bestScore = double.MinValue; int best = guess;
        for (int off = Math.Max(0, guess - range); off <= guess + range; off++)
        {
            double sxy = 0, sxx = 0;
            for (int i = 4410; i < n; i += 3) { if (off + i >= xc.Length) break; sxy += y[i] * xc[off + i]; sxx += xc[off + i] * xc[off + i]; }
            double score = Math.Abs(sxy) / Math.Sqrt(sxx + 1e-12);
            if (score > bestScore) { bestScore = score; best = off; }
        }
        return best;
    }

    // y[i] = sum_c g_c x_c[off + i] by least squares over i in [from, from + len)
    static double[] Regress(float[] y, int from, int len, float[] src, int nch, int off)
    {
        var A = new double[nch, nch]; var rhs = new double[nch];
        for (int i = from; i < from + len; i++)
        {
            int fi = off + i; if (fi * nch + nch > src.Length || i >= y.Length) break;
            for (int a = 0; a < nch; a++)
            {
                double xa = src[fi * nch + a];
                rhs[a] += xa * y[i];
                for (int b = 0; b < nch; b++) A[a, b] += xa * src[fi * nch + b];
            }
        }
        // Silent file channels in this section: keep them out (identity rows)
        for (int a = 0; a < nch; a++) if (A[a, a] < 1e-6) { for (int b = 0; b < nch; b++) { A[a, b] = 0; A[b, a] = 0; } A[a, a] = 1; rhs[a] = 0; }
        return Solve(A, rhs);
    }

    static double[] Solve(double[,] A, double[] b)
    {
        int n = b.Length; var M = (double[,])A.Clone(); var x = (double[])b.Clone();
        for (int p = 0; p < n; p++)
        {
            int piv = p; for (int r = p + 1; r < n; r++) if (Math.Abs(M[r, p]) > Math.Abs(M[piv, p])) piv = r;
            for (int c = 0; c < n; c++) { var t = M[p, c]; M[p, c] = M[piv, c]; M[piv, c] = t; }
            { var t = x[p]; x[p] = x[piv]; x[piv] = t; }
            for (int r = p + 1; r < n; r++) { double f = M[r, p] / M[p, p]; for (int c = p; c < n; c++) M[r, c] -= f * M[p, c]; x[r] -= f * x[p]; }
        }
        for (int p = n - 1; p >= 0; p--) { double s = x[p]; for (int c = p + 1; c < n; c++) s -= M[p, c] * x[c]; x[p] = s / M[p, p]; }
        return x;
    }

    static void Csv(string path, float[] s, int nch, int every)
    {
        using (var w = new StreamWriter(path))
        {
            w.WriteLine("frame," + string.Join(",", Enumerable.Range(1, nch).Select(c => "ch" + c)));
            for (int f = 0; f < s.Length / nch; f += every) w.WriteLine(f + "," + string.Join(",", Enumerable.Range(0, nch).Select(c => s[f * nch + c].ToString("R"))));
        }
    }

    static void WaitReleased(TestAudioEnvironmentStorage storage)
    {
        var output = storage.Physical[0].AudioInterface;
        Say("  in use before the show end is reported: " + output.IsDeviceInUse);
        double t = Ms;
        sHosts.IsShowRunning = false;   // the window's report after a reset (also ends the holding of a sound's own show start)
        bool released = SpinWait.SpinUntil(() => !output.IsDeviceInUse, 5000);
        Say(string.Format("Driver released after the show end: {0} ({1:0} ms); second process: {2}", released, Ms - t, RunProbe()));
    }

    // ---------------------------------------------------------------- tools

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

    static void WriteWav(string path, int fs, int nch, Func<int, int, double> sample, int frames)
    {
        using (var w = new WaveFileWriter(path, WaveFormat.CreateIeeeFloatWaveFormat(fs, nch)))
        {
            var buf = new float[frames * nch];
            for (int i = 0; i < frames; i++) for (int c = 0; c < nch; c++) buf[i * nch + c] = (float)sample(i, c);
            w.WriteSamples(buf, 0, buf.Length);
        }
    }

    // Raised-cosine fade in and out of `fade` frames
    static double Fade(int i, int frames, int fade)
    {
        if (i < fade) return 0.5 - 0.5 * Math.Cos(Math.PI * i / fade);
        if (i >= frames - fade) return 0.5 - 0.5 * Math.Cos(Math.PI * (frames - 1 - i) / fade);
        return 1;
    }

    static int Gen(string dir)
    {
        Directory.CreateDirectory(dir);
        int fs = 44100, f10 = fs / 100;
        int n = (int)(1.5 * fs);
        WriteWav(Path.Combine(dir, "tone500.wav"), fs, 1, (i, c) => 0.1 * Fade(i, n, f10) * Math.Sin(2 * Math.PI * 500 * i / fs), n);
        WriteWav(Path.Combine(dir, "tone750.wav"), fs, 1, (i, c) => 0.05 * Fade(i, n, f10) * Math.Sin(2 * Math.PI * 750 * i / fs), n);
        int nb = fs;
        WriteWav(Path.Combine(dir, "stereo500-750.wav"), fs, 2, (i, c) => Fade(i, nb, f10) * (c == 0 ? 0.1 * Math.Sin(2 * Math.PI * 500 * i / fs) : 0.05 * Math.Sin(2 * Math.PI * 750 * i / fs)), nb);
        // 48 kHz: 1, 10, 16 kHz, 0.7 s each with 10 ms fades, 50 ms apart
        int fs48 = 48000, seg = (int)(0.7 * fs48), gap = (int)(0.05 * fs48), f48 = fs48 / 100;
        double[] fr = { 1000, 10000, 16000 };
        WriteWav(Path.Combine(dir, "sweep48k.wav"), fs48, 1, (i, c) =>
        {
            int k = i / (seg + gap), j = i % (seg + gap);
            if (k > 2 || j >= seg) return 0;
            return 0.1 * Fade(j, seg, f48) * Math.Sin(2 * Math.PI * fr[k] * j / fs48);
        }, 3 * (seg + gap) - gap + gap);
        // A cosine at its crest from the first sample: the start blend must hide the step
        int n5 = 5 * fs;
        WriteWav(Path.Combine(dir, "cos1k.wav"), fs, 1, (i, c) => 0.1 * Fade(i, n5, f10) * 0 + 0.1 * Math.Cos(2 * Math.PI * 1000 * i / fs) * (i >= n5 - f10 ? Fade(i, n5, f10) : 1), n5);
        int nl = fs;
        WriteWav(Path.Combine(dir, "loud300.wav"), fs, 1, (i, c) => 0.6 * Fade(i, nl, f10) * Math.Sin(2 * Math.PI * 300 * i / fs), nl);
        WriteWav(Path.Combine(dir, "loud410.wav"), fs, 1, (i, c) => 0.6 * Fade(i, nl, f10) * Math.Sin(2 * Math.PI * 410 * i / fs), nl);
        int ns = (int)(0.4 * fs);
        WriteWav(Path.Combine(dir, "short1k.wav"), fs, 1, (i, c) => 0.03 * Fade(i, ns, f10) * Math.Sin(2 * Math.PI * 1000 * i / fs), ns);
        foreach (var f in Directory.GetFiles(dir, "*.wav")) using (var r = new WaveFileReader(f)) Console.WriteLine("{0}: {1}, {2:0.000} s", Path.GetFileName(f), r.WaveFormat, r.TotalTime.TotalSeconds);
        return 0;
    }

    static int Analyze(string path)
    {
        float[] s; int nch, fs;
        using (var r = new WaveFileReader(path)) { nch = r.WaveFormat.Channels; fs = r.WaveFormat.SampleRate; }
        s = ReadWav(path);
        int frames = s.Length / nch, win = fs / 10;
        Console.WriteLine("{0}: {1} channels, {2} Hz, {3:0.00} s; peak per channel {4}", Path.GetFileName(path), nch, fs, frames / (double)fs,
            string.Join(" ", Enumerable.Range(0, nch).Select(c => MaxAbs(Ch(s, nch, c)).ToString("0.000"))));
        for (int k = 0; k < frames / win; k++)
        {
            var parts = new List<string>();
            for (int c = 0; c < nch; c++)
            {
                double sum = 0, pk = 0;
                for (int i = 0; i < win; i++) { double v = s[(k * win + i) * nch + c]; sum += v * v; pk = Math.Max(pk, Math.Abs(v)); }
                var x = Ch(s, nch, c);
                double fz = ZeroCrossFreq(x, k * win, win, fs);
                parts.Add(string.Format("{0:0.000}/{1:0.000}/{2,5:0}", Math.Sqrt(sum / win), pk, fz));
            }
            Console.WriteLine("{0,5:0.0} s  {1}", k * 0.1, string.Join("  ", parts));
        }
        foreach (var sec in FindSections(s, nch, fs)) Console.WriteLine("section {0} at {1:0.00} s", sec.Item1, sec.Item2);
        return 0;
    }
}
