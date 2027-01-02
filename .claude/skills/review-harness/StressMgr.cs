// Stress of the real AudioManager: production queue and timer, a pumped SynchronizationContext as the UI thread,
// silent producers that follow a stopwatch and end on a "player" thread, text/slide doubles that end by themselves.
// Counts failed operations, unexpected reports, first-chance exceptions, reads of item state by the library off the
// UI thread, UI-thread-only calls made elsewhere, and the invariants checked after each round.
//
//   StressMgr.exe [all|stress|cues|missing|fades] [rounds] [seed]
//
// Built by build-harness.ps1 in this folder; see SKILL.md. Plays nothing, opens no device.
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Threading;
using AudioChannelLibrary;
using AudioPlayerLibrary;
using Common;
using PlayerActions;
using PlayerTests;
using Serilog;

[assembly: AssemblyProduct("NexT Player stress harness")]

static class Stats
{
    static readonly ConcurrentDictionary<string, int> sCounts = new ConcurrentDictionary<string, int>();
    public static void Count(string key) { sCounts.AddOrUpdate(key, 1, (k, v) => v + 1); }
    public static int Get(string key) { int v; return sCounts.TryGetValue(key, out v) ? v : 0; }
    public static IEnumerable<KeyValuePair<string, int>> All() { return sCounts.OrderBy(p => p.Key).ToList(); }
    public static void Clear() { sCounts.Clear(); }
}

/// The UI thread: one STA thread pumping a queue of posts.
sealed class UiContext : SynchronizationContext
{
    readonly BlockingCollection<Tuple<SendOrPostCallback, object>> mQueue = new BlockingCollection<Tuple<SendOrPostCallback, object>>();
    public readonly Thread Thread;

    public UiContext()
    {
        Thread = new Thread(Run) { IsBackground = true, Name = "UI" };
        Thread.SetApartmentState(ApartmentState.STA);
        Thread.Start();
    }

    void Run()
    {
        SetSynchronizationContext(this);
        foreach (var work in mQueue.GetConsumingEnumerable())
        {
            try { work.Item1(work.Item2); }
            catch (Exception ex) { Stats.Count("FAIL unhandled on the UI thread: " + ex.GetType().Name + ": " + ex.Message); }
        }
    }

    public override void Post(SendOrPostCallback d, object state) { mQueue.Add(Tuple.Create(d, state)); }

    public override void Send(SendOrPostCallback d, object state)
    {
        if (Thread.CurrentThread == Thread) { d(state); return; }
        using (var done = new ManualResetEventSlim())
        {
            Exception error = null;
            Post(s => { try { d(s); } catch (Exception ex) { error = ex; } finally { done.Set(); } }, state);
            done.Wait();
            if (error != null) throw new InvalidOperationException("UI call failed", error);
        }
    }

    public void Invoke(Action a) { Send(_ => a(), null); }
    public T Invoke<T>(Func<T> f) { T r = default(T); Send(_ => r = f(), null); return r; }
    public bool IsCurrent { get { return Thread.CurrentThread == Thread; } }
}

/// Where the items were read or called from.
static class Owned
{
    public static UiContext Ui;

    static readonly HashSet<string> sLibraryTypes = new HashSet<string> {
        "AudioPlaybackLibrary", "NotificationCollection", "PlaybackStatus", "TriggerReference", "AudioActions" };

    /// A read of item state off the UI thread: the library must make none; item code (effects) may.
    public static void Read(string what)
    {
        if (Ui == null || Ui.IsCurrent) return;

        var frames = new StackTrace(2, false).GetFrames() ?? new StackFrame[0];
        foreach (var frame in frames)
        {
            var type = frame.GetMethod()?.DeclaringType;
            if (type == null) continue;
            var asm = type.Assembly.GetName().Name;
            if (asm != "PlayerActions" && asm != "AudioPlayerLibrary") continue;
            while (type.DeclaringType != null) type = type.DeclaringType;
            if (sLibraryTypes.Contains(type.Name))
                Stats.Count("FAIL library read of " + what + " off the UI thread (" + type.Name + "." + frame.GetMethod().Name + ")");
            else
                Stats.Count("info item code read of " + what + " off the UI thread (" + type.Name + ")");
            return;
        }
    }

    /// A call the UI thread must make.
    public static void RequireUi(string what)
    {
        if (Ui != null && !Ui.IsCurrent) Stats.Count("FAIL " + what + " off the UI thread (" + Thread.CurrentThread.Name + ")");
    }
}

/// A silent sound: its position follows a stopwatch while it plays; the player thread ends it at its duration.
class StopwatchProducer : PlayerAction, ISoundProducer
{
    readonly object mLock = new object();
    Stopwatch mWatch;
    TimeSpan mBase;
    bool mHasPlayer;
    IReadOnlyList<ISoundAutomation> mGenerated = new List<ISoundAutomation>();

    public volatile bool IsSourceMissing;
    public int CannotStartReports;

    public event ISoundProducer.PositionChangedEventHandler PositionChanged;
    public event ISoundProducer.EndReachedEventHandler EndReached;
#pragma warning disable 67 // a missing file is passed over by the check, the start never fails here
    public event ISoundProducer.StartFailedEventHandler StartFailed;
#pragma warning restore 67

    bool IPlayerAction.IsPlaying
    {
        get { Owned.Read("IsPlaying"); return IsPlaying; }
        set { throw new NotSupportedException(); }
    }

    bool IPlayerAction.IsActive
    {
        get { Owned.Read("IsActive"); return IsActive; }
        set { IsActive = value; }
    }

    TimeSpan IPlayerAction.PlayPosition
    {
        get { Owned.Read("PlayPosition"); return PlayPosition; }
        set { PlayPosition = value; }
    }

    public IReadOnlyList<ISoundAutomation> GeneratedEffects
    {
        get { Owned.Read("GeneratedEffects"); return mGenerated; }
        set { Owned.RequireUi("GeneratedEffects set"); mGenerated = value; }
    }

    public bool IsMuted { get; set; }
    public double EffectiveVolume { get { return Volume; } }
    public double Balance { get; set; }
    public float Volume { get; set; } = 1.0f;
    public IList<ISoundAutomation> Effects { get; set; } = new List<ISoundAutomation>();
    public TimeSpan? UsablePlayFromPosition { get { return null; } }
    public PositionAutomationModes? PositionMode { get { return PositionAutomationModes.Balance; } }
    public SoundPosition OwnPosition { get { return default(SoundPosition); } }
    public SoundPosition EffectivePosition { get { return default(SoundPosition); } }

    public StartChecks CheckCanStart() { return IsSourceMissing ? StartChecks.SourceMissing : StartChecks.CanStart; }

    public void ReportCannotStart(StartChecks check)
    {
        Owned.RequireUi("ReportCannotStart");
        Interlocked.Increment(ref CannotStartReports);
        Stats.Count("info cannot-start reports");
    }

    public double GetEffectiveVolume() { return Volume; }
    public void SetEffectiveVolume(ISoundAutomation sender, double newVolume) { Stats.Count("info effect volume set"); }
    public SoundPosition GetEffectivePosition() { return default(SoundPosition); }
    public void SetEffectivePosition(ISoundAutomation sender, SoundPosition? position) { }
    public void SimulateEndReached() { EndOnPlayerThread(); }

    public override void PrepareStart() { PrepareStartAt(TimeSpan.Zero); }

    public void PrepareStartAt(TimeSpan position)
    {
        Owned.RequireUi("PrepareStart");
        base.PrepareStart();
        lock (mLock) { mHasPlayer = true; mBase = position; mWatch = null; }
        SetPlayPosition(position);
    }

    public override void Start()
    {
        Owned.RequireUi("Start");
        base.Start();
        lock (mLock) { if (mHasPlayer && mWatch == null) mWatch = Stopwatch.StartNew(); }
    }

    public override void Stop(bool intendedResume)
    {
        Owned.RequireUi("Stop");
        lock (mLock)
        {
            if (mWatch != null) { mBase += mWatch.Elapsed; mWatch = null; }
            if (!intendedResume) mHasPlayer = false;
        }
        base.Stop(intendedResume);
    }

    /// As PlayerActionFile: the position read from the player, Nothing without one.
    public override TimeSpan? UpdatePlayPosition()
    {
        lock (mLock)
        {
            if (!mHasPlayer) return null;
            var position = mBase + (mWatch == null ? TimeSpan.Zero : mWatch.Elapsed);
            SetPlayPosition(position);
            return position;
        }
    }

    /// A seek by the operator (UI thread): the player goes on from there.
    protected override void OnPlayPositionChanged()
    {
        lock (mLock)
        {
            if (!mHasPlayer) return;
            mBase = PlayPosition;
            if (mWatch != null) mWatch = Stopwatch.StartNew();
        }
        PositionChanged?.Invoke(this);
    }

    /// The player thread's look: ends the sound at its duration, as a file's MediaEnded does.
    public void CheckEnd()
    {
        lock (mLock)
        {
            if (!mHasPlayer || mWatch == null || mBase + mWatch.Elapsed < Duration) return;
        }
        EndOnPlayerThread();
    }

    void EndOnPlayerThread()
    {
        lock (mLock)
        {
            if (!mHasPlayer) return;
            mHasPlayer = false;
            mWatch = null;
        }
        base.Stop(false);
        SetPlayPosition(TimeSpan.Zero);
        EndReached?.Invoke(this);
    }
}

/// A text or slide action: it ends by itself after EndAfterMs (0: inside its start, as a text without a timer;
/// negative: never, as a slide), on the UI thread, as a text window's timer does.
class StopwatchCue : PlayerAction, IPlayerAction
{
    Timer mTimer;
    int mRun;
    Stopwatch mWatch;
    int mLeftMs;

    public int EndAfterMs;

    bool IPlayerAction.IsPlaying
    {
        get { Owned.Read("IsPlaying"); return IsPlaying; }
        set { throw new NotSupportedException(); }
    }

    bool IPlayerAction.IsActive
    {
        get { Owned.Read("IsActive"); return IsActive; }
        set { IsActive = value; }
    }

    bool mIsPrepared;

    public override void PrepareStart()
    {
        Owned.RequireUi("PrepareStart");
        base.PrepareStart();
        mLeftMs = EndAfterMs;
        mIsPrepared = true;
    }

    public override void Start()
    {
        Owned.RequireUi("Start");
        var isResume = IsPaused;

        // A start is prepared, a resume follows a pause; anything else shows the text again or advances the slide
        if (!isResume && !mIsPrepared) Stats.Count("FAIL cue started again without a prepare or a pause: " + Name);
        mIsPrepared = false;
        base.Start();
        if (!isResume && mLeftMs == 0) { base.Stop(false); return; }
        if (mLeftMs < 0) return;

        var run = ++mRun;
        mWatch = Stopwatch.StartNew();
        mTimer?.Dispose();
        mTimer = new Timer(_ => Owned.Ui.Post(s => { if (run == mRun && IsPlaying) { mRun++; base.Stop(false); } }, null),
                           null, Math.Max(1, mLeftMs), Timeout.Infinite);
    }

    public override void Stop(bool intendedResume)
    {
        Owned.RequireUi("Stop");
        mRun++;
        mTimer?.Dispose();
        mTimer = null;
        if (intendedResume && mWatch != null && mLeftMs > 0) mLeftMs = Math.Max(1, mLeftMs - (int)mWatch.ElapsedMilliseconds);
        base.Stop(intendedResume);
    }
}

class MessageLog : IMessageLog
{
    public void ClearLog(string reason, string shortReason) { }
    public void LogKeyError(string f, params object[] a) { }
    public void LogLicenseWarning(string f, params object[] a) { }
    public void LogFileError(string f, params object[] a) { Stats.Count("info file error"); }
    public void LogAudioError(string f, params object[] a) { Stats.Count("FAIL message list: " + string.Format(f, a)); }
    public void LogWarning(string f, params object[] a) { }
    public void LogInformation(string f, params object[] a) { }
    public void LogPowerPointError(string f, params object[] a) { }
    public void LogTriggerInfo(IEnumerable<TriggerSummary> l) { }
    public void LogDurationWork(bool w) { }
    public void LogWaveformWork(bool w) { }
    public void LogTriggerMessage(string f, params object[] a) { Stats.Count("info trigger message: " + f); }
    public void LogVoiceInfo(VoiceMessages m, params object[] a) { }
    public void LogFileCacheInfo(int s) { }
    public void LogSampleCacheInfo(int s) { }
    public void LogFigureCacheInfo(long s) { }
    public void LogCommandExecuted(CommandMessages m, params object[] a) { }
}

class ErrorReport : IUnexpectedErrorReport
{
    public void Report(Exception ex, string source) { Stats.Count("FAIL unexpected error (" + source + "): " + ex.GetType().Name + ": " + ex.Message); }
}

class EffectDuration : IEffectDurationConfiguration
{
    public TimeSpan DefaultDuration { get; set; } = TimeSpan.FromSeconds(1);
}

class ExactTimeService : ITimeService
{
    static readonly DateTime sBase = new DateTime(1970, 1, 1);
    public double GetCurrentTime() { return GetTime(DateTime.Now); }
    public DateTime ToDateTime(double millis) { return sBase.AddMilliseconds(millis); }
    public double GetTime(DateTime ts) { return (ts - sBase).TotalMilliseconds; }
}

static class Program
{
    static UiContext sUi;
    static Random sRandom;
    static PlayerActionCollection sList;
    static AudioManager sManager;
    static volatile PlaylistState sState;
    static readonly List<StopwatchProducer> sProducers = new List<StopwatchProducer>();
    static volatile bool sIsPlayerRunning;

    static int Main(string[] args)
    {
        var scenario = args.Length > 0 ? args[0] : "all";
        var rounds = args.Length > 1 ? int.Parse(args[1]) : 0;
        var seed = args.Length > 2 ? int.Parse(args[2]) : Environment.TickCount;
        Console.WriteLine($"StressMgr {scenario}, seed {seed}");
        sRandom = new Random(seed);

        sUi = new UiContext();
        Owned.Ui = sUi;
        InterfaceMapper.SetInstance<ILogger>(new LoggerConfiguration().CreateLogger());
        InterfaceMapper.SetInstance<IMessageLog>(new MessageLog());
        InterfaceMapper.SetInstance<IUnexpectedErrorReport>(new ErrorReport());
        InterfaceMapper.SetInstance<IEffectDurationConfiguration>(new EffectDuration());
        InterfaceMapper.SetInstance<IEffectGenerator>(new EffectGenerator());
        InterfaceMapper.SetInstance<IVolumeConfiguration>(new TestConfig());
        InterfaceMapper.SetInstance<ITimeService>(new ExactTimeService());

        AppDomain.CurrentDomain.FirstChanceException += (s, e) =>
        {
            var site = e.Exception.TargetSite;
            // Assembly probing (serializer and resource assemblies that do not exist) is not a failure
            var isProbe = e.Exception is System.IO.FileNotFoundException && site?.Name == "_nLoad";
            Stats.Count((isProbe ? "info" : "FAIL") + " first-chance " + e.Exception.GetType().Name + " in " +
                        (site == null ? "?" : site.DeclaringType?.Name + "." + site.Name) + " on " +
                        (Thread.CurrentThread.Name ?? "pool"));
        };

        var player = new Thread(PlayerLoop) { IsBackground = true, Name = "Player" };
        sIsPlayerRunning = true;
        player.Start();

        var failed = 0;
        foreach (var name in scenario == "all" ? new[] { "stress", "cues", "missing", "fades" } : new[] { scenario })
        {
            Stats.Clear();
            var watch = Stopwatch.StartNew();
            var done = Run(name, rounds);
            var fails = Stats.All().Where(p => p.Key.StartsWith("FAIL")).ToList();
            Console.WriteLine($"{(fails.Any() ? "FAIL" : "PASS")} {name}: {done} rounds in {watch.Elapsed.TotalSeconds:0.0} s");
            foreach (var pair in Stats.All()) Console.WriteLine($"  {pair.Value,6} {pair.Key}");
            if (fails.Any()) failed++;
        }

        sIsPlayerRunning = false;
        return failed;
    }

    static void PlayerLoop()
    {
        while (sIsPlayerRunning)
        {
            StopwatchProducer[] producers;
            lock (sProducers) producers = sProducers.ToArray();
            foreach (var p in producers) p.CheckEnd();
            Thread.Sleep(5);
        }
    }

    static int Run(string name, int rounds)
    {
        switch (name)
        {
            case "stress": return RunStress(rounds > 0 ? rounds : 20);
            case "cues": return RunCues(rounds > 0 ? rounds : 60);
            case "missing": return RunMissing(rounds > 0 ? rounds : 60);
            case "fades": return RunFades(rounds > 0 ? rounds : 60);
            default: throw new ArgumentException("Unknown scenario " + name);
        }
    }

    // ---- set-up ----

    static StopwatchProducer Producer(string name, int ms, ExecutionTypes exec, DelayTypes delay = DelayTypes.Manual, int delayMs = 0)
    {
        var p = new StopwatchProducer
        {
            Name = name, ExecutionType = exec, HasDuration = true, Duration = TimeSpan.FromMilliseconds(ms)
        };
        // A cross-fade has set its own delay type (before the end of the producer above)
        if (exec != ExecutionTypes.MainCrossFade)
        {
            p.DelayType = delay;
            p.DelayReference = DelayReferences.LastProducer;
        }

        p.DelayBefore = TimeSpan.FromMilliseconds(delayMs);
        lock (sProducers) sProducers.Add(p);
        return p;
    }

    static StopwatchCue Cue(string name, ExecutionTypes exec, DelayTypes delay = DelayTypes.Manual, int delayMs = 0)
    {
        return new StopwatchCue
        {
            Name = name, ExecutionType = exec, HasDuration = false, DelayType = delay,
            DelayReference = DelayReferences.LastProducer, DelayBefore = TimeSpan.FromMilliseconds(delayMs)
        };
    }

    static void CreateManager(params PlayerAction[] items)
    {
        lock (sProducers) sProducers.Clear();
        sUi.Invoke(() =>
        {
            sList = new PlayerActionCollection();
            foreach (var item in items)
            {
                var p = item as StopwatchProducer;
                if (p != null) lock (sProducers) sProducers.Add(p);
                sList.Items.Add(item);
            }

            sManager = new AudioManager(20, sList);
            sManager.PlaybackStarted += (s, a) => a.IsActive = true;
            sManager.PlaybackEnded += (s, a) => a.IsActive = false;
            sManager.StateChanged += (s, state) => sState = state;
            sManager.SetPlaylist(sList);
        });
    }

    static void DisposeManager()
    {
        sUi.Invoke(() => sManager.Reset());
        Drain();
        sUi.Invoke(() => sManager.Dispose());
    }

    static PlayerAction Item(string name) { return sUi.Invoke(() => sList.Items.First(a => a.Name == name)); }

    /// Let the worker and the UI thread run what is queued (ticks go on meanwhile).
    static void Drain(int ms = 150)
    {
        Thread.Sleep(ms);
        sUi.Invoke(() => { });
        Thread.Sleep(20);
        sUi.Invoke(() => { });
    }

    static void Pause(int maxMs) { Thread.Sleep(sRandom.Next(maxMs + 1)); }

    // ---- commands, given on the UI thread as the window does ----

    static void Play(PlayerAction a, ExecutionTypes interrupt, ManualStarts command) { sUi.Invoke(() => sManager.Play(a, interrupt, command)); }
    static void Next() { sUi.Invoke(() => { var n = sState?.NextAction; if (n != null) sManager.Play(n, ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext); }); }
    static void Restart(PlayerAction a) { sUi.Invoke(() => sManager.Restart(a, ExecutionTypes.MainStopPrev, ManualStarts.PlayAgain)); }
    static void PauseAll() { sUi.Invoke(() => sManager.PauseAll()); }
    static void ResumeAll() { sUi.Invoke(() => sManager.ResumeAll()); }
    static void StopSingle(PlayerAction a) { sUi.Invoke(() => sManager.StopSingle(a)); }
    static void Reset() { sUi.Invoke(() => sManager.Reset()); }

    static void CheckNoOrphans(string when)
    {
        Reset();
        Drain();
        var playing = sUi.Invoke(() => sList.Items.Where(a => a.IsPlaying || a.IsPaused).Select(a => a.Name).ToList());
        foreach (var n in playing) Stats.Count("FAIL still playing or paused after a reset (" + when + "): " + n);
        var active = sUi.Invoke(() => sManager.IsActive);
        if (active) Stats.Count("FAIL manager active after a reset (" + when + ")");
        var generated = sUi.Invoke(() => sList.Items.OfType<StopwatchProducer>().Sum(p => p.GeneratedEffects.Count));
        if (generated > 0) Stats.Count("FAIL generated effects left on producers after a reset (" + when + ")");
    }

    // ---- scenarios ----

    /// Random transport, seeks and edits on a list with every kind of item; the M5 successor.
    static int RunStress(int rounds)
    {
        var items = new PlayerAction[]
        {
            Producer("A", 700, ExecutionTypes.MainContinuePrev),
            Producer("a1", 400, ExecutionTypes.Parallel, DelayTypes.TimedFromStart, 100),
            Cue("t1", ExecutionTypes.MainContinuePrev, DelayTypes.TimedFromStart, 50),
            Producer("B", 900, ExecutionTypes.MainContinuePrev, DelayTypes.TimedAfterEnd, 0),
            Producer("C", 800, ExecutionTypes.MainCrossFade),
            Cue("u1", ExecutionTypes.Parallel, DelayTypes.TimedFromStart, 100),
            Producer("D", 600, ExecutionTypes.MainContinuePrev, DelayTypes.TimedAfterEnd, 50),
            Producer("b1", 300, ExecutionTypes.Parallel, DelayTypes.TimedAfterEnd, 0),
            Producer("E", 1000, ExecutionTypes.MainCrossFade),
            Cue("t2", ExecutionTypes.MainContinuePrev),
            Producer("F", 500, ExecutionTypes.MainContinuePrev),
        };
        ((StopwatchProducer)items[4]).DelayBefore = TimeSpan.FromMilliseconds(150);
        ((StopwatchProducer)items[8]).DelayBefore = TimeSpan.FromMilliseconds(200);
        CreateManager(items);

        for (var round = 0; round < rounds; round++)
        {
            var end = DateTime.UtcNow.AddSeconds(2);
            while (DateTime.UtcNow < end)
            {
                StressStep();
                Pause(15);
            }

            ResumeAll();
            CheckNoOrphans("stress round " + round);
        }

        DisposeManager();
        return rounds;
    }

    static void StressStep()
    {
        var all = sUi.Invoke(() => sList.Items.ToList());
        var any = all[sRandom.Next(all.Count)];
        var cue = any as StopwatchCue;
        if (cue != null) cue.EndAfterMs = sRandom.Next(-1, 200);

        switch (sRandom.Next(14))
        {
            case 0: case 1: case 2: Next(); Stats.Count("info op next"); break;
            case 3: Play(any, ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected); Stats.Count("info op play selected"); break;
            case 4: Restart(any); Stats.Count("info op restart"); break;
            case 5: PauseAll(); Stats.Count("info op pause"); break;
            case 6: ResumeAll(); Stats.Count("info op resume"); break;
            case 7: StopSingle(any); Stats.Count("info op stop"); break;
            case 8: if (sRandom.Next(4) == 0) { Reset(); Stats.Count("info op reset"); } break;
            case 9: sUi.Invoke(() => sManager.SetNextAction(any)); Stats.Count("info op set next"); break;
            case 10:
                var p = any as StopwatchProducer;
                if (p != null) sUi.Invoke(() => { if (p.IsPlaying) p.PlayPosition = TimeSpan.FromMilliseconds(sRandom.Next((int)p.Duration.TotalMilliseconds)); });
                Stats.Count("info op seek");
                break;
            case 11:
                sUi.Invoke(() =>
                {
                    var from = sRandom.Next(sList.Items.Count);
                    var moved = sList.Items[from];
                    sList.Items.RemoveAt(from);
                    sList.Items.Insert(sRandom.Next(sList.Items.Count + 1), moved);
                });
                Stats.Count("info op move");
                break;
            case 12:
                sUi.Invoke(() =>
                {
                    var index = sList.Items.IndexOf(any);
                    if (index < 0) return;
                    sList.Items.RemoveAt(index);
                    sList.Items.Insert(index, any);
                });
                Stats.Count("info op delete and insert");
                break;
            case 13:
                var sp = any as StopwatchProducer;
                if (sp != null) sp.IsSourceMissing = sRandom.Next(3) == 0;
                sUi.Invoke(() => any.DelayBefore = TimeSpan.FromMilliseconds(sRandom.Next(300)));
                Stats.Count("info op edit");
                break;
        }
    }

    /// Cues ending by themselves around pause, restart, stop and reset; the invariants after each round.
    static int RunCues(int rounds)
    {
        CreateManager(
            Producer("A", 60000, ExecutionTypes.MainContinuePrev),
            Cue("T", ExecutionTypes.MainContinuePrev),
            Cue("U", ExecutionTypes.Parallel),
            Producer("B", 60000, ExecutionTypes.MainContinuePrev));
        var a = Item("A");
        var b = Item("B");
        var t = (StopwatchCue)Item("T");
        var u = (StopwatchCue)Item("U");

        for (var round = 0; round < rounds; round++)
        {
            Reset();
            Drain(60);
            t.EndAfterMs = RandomEnd();
            u.EndAfterMs = RandomEnd();
            Play(a, ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext);
            Play(t, ExecutionTypes.MainContinuePrev, ManualStarts.PlaySelected);
            Play(u, ExecutionTypes.Parallel, ManualStarts.PlayParallel);

            for (var i = sRandom.Next(2, 5); i > 0; i--)
            {
                Pause(40);
                switch (sRandom.Next(8))
                {
                    case 7: Play(b, ExecutionTypes.MainContinuePrev, ManualStarts.PlaySelected); break;
                    case 0: PauseAll(); break;
                    case 1: ResumeAll(); break;
                    case 2: t.EndAfterMs = RandomEnd(); Restart(t); break;
                    case 3: u.EndAfterMs = RandomEnd(); Restart(u); break;
                    case 4: StopSingle(t); break;
                    case 5: if (sRandom.Next(3) == 0) Reset(); break;
                    case 6: t.EndAfterMs = RandomEnd(); Play(t, ExecutionTypes.MainContinuePrev, ManualStarts.PlaySelected); break;
                }
            }

            ResumeAll();
            Drain();
            CheckPauseAndResume("cues round " + round);
            CheckNoOrphans("cues round " + round);
        }

        DisposeManager();
        return rounds;
    }

    static int RandomEnd()
    {
        var kind = sRandom.Next(4);
        return kind == 0 ? 0 : kind == 1 ? -1 : sRandom.Next(1, 60);
    }

    /// A pause pauses exactly what plays (not a cue that has ended by itself); a resume resumes exactly that.
    static void CheckPauseAndResume(string when)
    {
        var playing = sUi.Invoke(() => sList.Items.Where(x => x.IsPlaying).Select(x => x.Name).ToList());
        PauseAll();
        Drain();
        var paused = sUi.Invoke(() => sList.Items.Where(x => x.IsPaused).Select(x => x.Name).ToList());
        foreach (var n in paused.Except(playing)) Stats.Count("FAIL paused though it had ended: " + n);
        foreach (var n in playing.Except(paused)) Stats.Count("FAIL playing but not paused: " + n);
        ResumeAll();
        Drain();
        var resumed = sUi.Invoke(() => sList.Items.Where(x => x.IsPlaying).Select(x => x.Name).ToList());
        foreach (var n in resumed.Except(paused)) Stats.Count("FAIL playing after the resume though not paused: " + n);
        foreach (var n in paused.Except(resumed)) Stats.Count("FAIL paused but not resumed: " + n);
        Stats.Count("info pause checks");
    }

    /// Starts of a producer whose file is missing (by hand and by a trigger): passed over, reported on the UI thread.
    static int RunMissing(int rounds)
    {
        CreateManager(
            Producer("A", 150, ExecutionTypes.MainContinuePrev),
            Producer("M", 300, ExecutionTypes.MainContinuePrev, DelayTypes.TimedAfterEnd, 0),
            Producer("p", 200, ExecutionTypes.Parallel, DelayTypes.TimedFromStart, 0),
            Producer("C", 200, ExecutionTypes.MainContinuePrev, DelayTypes.TimedAfterEnd, 0));
        var a = Item("A");
        var m = (StopwatchProducer)Item("M");

        for (var round = 0; round < rounds; round++)
        {
            m.IsSourceMissing = sRandom.Next(2) == 0;
            Play(a, ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext);

            for (var i = sRandom.Next(1, 4); i > 0; i--)
            {
                Pause(150);
                switch (sRandom.Next(4))
                {
                    case 0: Next(); break;
                    case 1: PauseAll(); Pause(30); ResumeAll(); break;
                    case 2: Restart(m); break;
                    case 3: Play(m, ExecutionTypes.MainStopPrev, ManualStarts.PlaySelected); break;
                }
            }

            Drain(400);
            CheckNoOrphans("missing round " + round);
        }

        if (m.CannotStartReports == 0) Stats.Count("FAIL the missing file was never reported");
        DisposeManager();
        return rounds;
    }

    /// Cross-fades (generated fades) with "Next", pauses and seeks near the end.
    static int RunFades(int rounds)
    {
        var b = Producer("B", 600, ExecutionTypes.MainCrossFade);
        var c = Producer("C", 600, ExecutionTypes.MainCrossFade);
        CreateManager(Producer("A", 600, ExecutionTypes.MainContinuePrev), b, c, Producer("D", 400, ExecutionTypes.MainContinuePrev));
        sUi.Invoke(() => { b.DelayBefore = TimeSpan.FromMilliseconds(200); c.DelayBefore = TimeSpan.FromMilliseconds(200); });
        var a = (StopwatchProducer)Item("A");

        for (var round = 0; round < rounds; round++)
        {
            Play(a, ExecutionTypes.MainContinuePrev, ManualStarts.PlayNext);

            for (var i = sRandom.Next(2, 6); i > 0; i--)
            {
                Pause(120);
                switch (sRandom.Next(5))
                {
                    case 0: case 1: Next(); break;
                    case 2: PauseAll(); Pause(40); ResumeAll(); break;
                    case 3: sUi.Invoke(() => { if (a.IsPlaying) a.PlayPosition = TimeSpan.FromMilliseconds(450); }); break;
                    case 4: Restart(a); break;
                }
            }

            Drain(500);
            CheckNoOrphans("fades round " + round);
        }

        DisposeManager();
        return rounds;
    }
}
