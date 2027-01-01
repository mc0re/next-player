Status: 2026-12-31 OPEN, stages 1 to 4 built (1 and 2 merged; 3 and 4 on `feature/output-mixer-stage3`): every output
type plays through one device host per device, one reader per file per device, no allocation on the audio thread,
`VolumeProvider` gone (unit-tested; checked silently on ASIO4ALL, Wave Out, DirectSound and WASAPI; played and measured
on ASIO4ALL; not yet judged by ear); device threads raised to MMCSS "Pro Audio"; the "Clipped" mark by the clock has a
clear button; a resampled file is kept below clipping by its measured true peak (setting, on by default; the peak is
saved in the playlist like the duration); the Wave Out buffer is a per-computer setting (200 ms in 2 buffers by
default, or 100 ms in 3). Next: review and merge of stage 3/4; the user's listening checks (below).

# One stream per output device, with a mixer in front

## Goal

Every output device is opened once. Everything that plays on it - every file, every channel of the device the
environment uses - goes through a mixer into that one multi-channel stream, for all output types (Wave Out,
DirectSound, WASAPI, ASIO). Then:

- the channels of one device are synchronous sample for sample, which the delays and the 3D positioning rely on;
- an ASIO driver that allows one opening per program works with several outputs and several files at once;
- a sound starts without opening a device (no start latency of the device, no cut beginning).

## Known

### How a file reaches its devices today

- One `NAudioPlayer` per file action (`PlayerActionFile.vb:1082`), with a thread of its own ("Player thread",
  AboveNormal, a `Dispatcher`; `NAudioPlayer.vb:257`). Every call is marshalled there (`BeginExecute`, `Execute`).
  `Open(file, 0)` only reads the duration (`IDurationPlayer`); `PlayAndForget` (voice feedback) plays a 44.1 kHz
  16-bit mono stream the same way.
- `CollectLinks` (`NAudioPlayer.vb:746`) creates, per LINK of the logical channel, one `AudioPlayerInfo`
  (`CreateOutput`, `:766`): a new `IWavePlayer` from `AudioInterface.CreatePlayer()`, a new reader of the file
  (`FileCache.CreateStream`: the file's bytes are cached, a `WaveFileReader` / `Mp3FileReader` / `AiffFileReader` is
  made per call, `FileCache.vb:90`), and a `VolumeProvider` (`reader.ToSampleProvider()`), then `Init`. Two outputs
  on one device are two device streams; an mp3 on four outputs is decoded four times.
- `VolumeProvider` (`AudioChannelLibrary/Sample providers/VolumeProvider.vb:308`): format = the FILE's sample rate,
  IEEE float, `AudioInterface.Channels` channels (`:321`); it writes only the column `DeviceChannel - 1` and zeroes
  the rest (`:430`, `:551`), clamps to +-1 (`TrimSample`). Its own `DelayedBuffer` keeps the source history for
  the link's delays (`MaxDelayMilliseconds` 1000); coefficients from the `CoefficientGenerator`, rounded to whole
  frames of the file's rate; blends / glides / pause fade per provider; it adds its peak and RMS to the physical
  channel's `OutputLevelMeter` (`:638`); `ITestDataWriter` records what it wrote.
- Selecting channels within a device: only by that column; no output type uses a channel offset. `Channels` is
  read from the device for Wave Out (`WaveOutCapabilities.Channels`) and ASIO (`DriverOutputChannelCount`, only
  when the interface had no driver yet: `AsioAudioInterface.vb:239`; choosing another driver keeps the old count,
  `:63`); WASAPI and DirectSound keep the default 2 (`AudioOutputInterfaceBase.vb:21`), so their channels 3 and up
  cannot be chosen (`DeviceChannel` is limited to `Channels` in the output editor).
- Who converts the file's rate to the device's: WASAPI shared - Windows, `WasapiOut.Init` passes
  `AUTOCONVERTPCM | SRC_DEFAULT_QUALITY` (0x88000000, NAudio IL); Wave Out and DirectSound - the Windows audio
  engine; ASIO - nobody: `AsioOut.Init` sets the driver's rate to the stream's (the file's) rate and throws
  "SampleRate is not supported" when the driver cannot (IL).
- `CreatePlayer` per type: Wave Out `WaveOutEvent` (default 300 ms in 2 buffers, IL; `Nothing` for a missing
  number); DirectSound `DirectSoundOut(guid, Latency)` (Latency saved, default 100 ms; `Nothing` for a missing
  GUID); WASAPI `WasapiOut(device, Shared, event sync, Latency)` (saved, default 100 ms; shared mode only, no
  exclusive mode); ASIO `New AsioOut(DriverName)` (driver's preferred buffer: ASIO4ALL 512 frames, min 64, max
  2048; `AutoStop` on). One `AsioOut` per link on the same driver.
- Start / stop / pause / seek (`NAudioPlayer.vb:804-855`): `Play` resumes every provider and calls `Play` on every
  device player; `Pause` only fades the providers (devices run on, reading silence); `Stop` and `Dispose` fade
  (`FadeOutThen`, a `DispatcherTimer` polls `IsFadedOut`, 2 s fallback), then stop or close the devices. A failing
  device operation releases that output (`RunOnOutputs`); `PlaybackStopped` of a device (end, error) marks its output
  stopped and `MediaEnded` follows when all are. `Position` set moves every reader on the player thread
  (`SetPositionUnsafe`, `:217`) while the device threads may be reading them (a race, no fade).
- Threads: the caller (UI thread, the manager's operation thread) -> the player thread (open, play, stop, seek,
  `PlaybackInfo`) -> the device threads (`WaveOutEvent`, `DirectSoundOut`, `WasapiOut` threads of their own; the
  ASIO driver's callback thread) read the providers; coefficient changes come on the thread of the property change
  and are handed over under `mCoefLock`. The audio path allocates: `DelayedBuffer.ProvideBuffer` (LINQ per read),
  `FindReadPosition` (`Skip` per sample with a delay), `ChannelModifierCollection.Transition` (new collection per
  frame while a blend or glide runs).
- Test tones (`AudioPhysicalChannel.PlayTestSound`, UI thread): a device player of their own with a 44.1 kHz mono
  `SignalGenerator` through a `VolumeProvider`. On ASIO this takes the driver a second time.
- `OutputWarmUp` (pool thread, 500 ms debounce): opens and closes one player per shared device of the environment
  (silence 44.1 kHz, `Init` only) so the first open of a process is not the first start's; ASIO left out.
  `OutputKeepAwake` (setting `KeepOutputsAwake`) holds a silent 44.1 kHz stream per shared device all the time the
  setting is on. Device key: `OutputWarmUp.GetDeviceKey` (Wave Out number, WASAPI ID, DirectSound GUID).
- Level meters: `OutputLevelMeter` gets every provider's own samples (with several sources the peak is the largest
  of theirs, not of the mix); `OutputLevelReader` (UI) and `OutputLevelLog` read it; `EndpointMeter` reads the
  Windows endpoint (none for ASIO).
- Device changes: `AudioChangedListener.DevicesUpdated` (pool thread) refreshes the device lists, re-checks the
  environment's devices and renews the warm-up / keep-awake streams; a playing output whose device fails ends
  through `PlaybackStopped`. ASIO's `DriverResetRequest` is not handled. An output's device or `DeviceChannel`
  changed while playing applies to the next start only.
- Measured on the development machine (`C:\Temp\next-player\output-mixer\round1`, no sound): ASIO4ALL v2 has 2
  outputs (Int32LSB), runs at 44100, supports 44.1 / 48 / 96 kHz, loading the driver takes about 0.4 s; it can be
  loaded and initialised twice in one process (whether two instances can create buffers and play at once is not
  known). The three WASAPI endpoints (Realtek speakers, Dell monitor, Jabra headset) mix at 48 kHz, 2 channels,
  float, extensible; device period 10 ms.
- Resamplers (`resampler\result.txt` there, 512-frame reads, x86): NAudio's `WdlResamplingSampleProvider` (linear
  interpolation and a 2-pole filter) loses 2 dB at 10 kHz, 8.8 dB at 15 kHz, 22 dB at 18 kHz, residual -23 dB at
  10 kHz: not usable. `NAudio.Dsp.WdlResampler` in sinc mode, 64 taps: within 0.06 dB to 20 kHz, residual below
  -74 dB to 15 kHz, 4.4 % of one core per stereo file (16 taps: 1.9 %, -2.5 dB at 20 kHz). Neither allocates
  after the first reads.
- NAudio parts (IL of 2.4.0): `MixingSampleProvider` needs IEEE float and inputs of one format, holds a lock over
  its input list during `Read`, drops an input that reads short and raises `MixerInputEnded` on the audio thread;
  `MultiplexingSampleProvider` routes input channels one to one (no sum); `AsioOut.ChannelOffset` shifts the
  stream's first channel; the ASIO float converters clamp. `WaveFormatExtensible(rate, bits, channels, mask)` exists.
- Synchronism holds inside one device. Two devices keep clocks of their own and drift; no mixer changes that.

## Design

- `OutputDeviceHost` (AudioChannelLibrary), one per device key (`AudioOutputInterfaceBase.GetDeviceKey`, moved
  from `OutputWarmUp`): owns the one `IWavePlayer`, `Init` once with its `DeviceMixer`, `Play` once; the stream
  runs and plays silence between sounds until the host closes. Format: the device's rate and channel count
  (WASAPI: the endpoint's mix format; Wave Out and DirectSound: the mix format of their endpoint, found with
  `FindEndpointId`; ASIO: see question 4, all driver channels); `WaveFormatExtensible` above two channels. Opens
  and closes on a pool thread, never on the audio or UI thread.
- `OutputDeviceHosts` (`IOutputDeviceHosts`, `InterfaceMapper`): the registry; `IsShowRunning` (set by the window
  from the manager: `IsActive OrElse IsSounding`), the keep-awake setting, `DevicesUpdated`, `CloseAll` at exit.
  A host is open while the show runs, or while it has inputs (a sound, a test tone, the voice feedback); after
  that it closes once its last input has faded out. Shared hosts stay open between shows only with the keep-awake
  setting; ASIO never.
- `DeviceMixer` (`ISampleProvider`, audio thread): an immutable array of inputs swapped by compare-exchange (no
  lock on the audio thread), a scratch mix buffer allocated once; sums every input's channels, measures per device
  channel (peak, RMS, samples above full scale) into the meters of the physical channels on it, clamps, writes the
  device buffer sample by sample (it may be a `WaveBuffer`), always returns the full count.
- `DeviceInput`, one per file per device: the file's links on that device are added in one step, so all their
  channels start in the same read and stay sample-exact (delays in device frames). Chain: reader ->
  `ToSampleProvider` -> sinc resampler (only when the file's rate differs) -> the link writers. Pause, stop fade,
  blends and glides as today, latched once per read for all its channels; a seek is stored and applied at the start
  of the next read on the audio thread; at its end (source and delay tail done) or after a stop fade it is dropped
  by the mixer, and the player disposes the reader only after that.
- `NAudioPlayer`: groups the links by device, adds one `DeviceInput` per host, waits for the host's open (as today
  for the device), raises `MediaEnded` when all its inputs ended; a host failure (`PlaybackStopped` with an error)
  ends the inputs on it with the message, closes the host, and the next start opens it again.
- Test tones and the voice feedback become inputs of the hosts. The meters read the mix (what the device gets).
  Clipping: the mixer counts samples above full scale per device channel; the level bar shows it, and the message
  list warns once per output per show; no limiter.
- Obsolete: `OutputKeepAwake` (an idle host is the silent stream); the per-provider level measuring. `OutputWarmUp`
  stays for the first open of a process (shared devices), skipping open hosts.
- Latency: one device buffer, but a new sound waits behind the silence already queued: up to the device latency
  (Wave Out today 300 ms). Hosts get shorter buffers (question 6). ASIO: the driver's buffer.

## Stage 1 as built

- `AudioChannelLibrary/Output hosts`: `IOutputDeviceHosts` / `OutputDeviceHosts` (registry, `InterfaceMapper`, created
  in `Application.OnStartup`, `CloseAll` in `OnExit`) and `OutputDeviceHost` (one per `GetDeviceKey()`; opens, plays,
  stops and closes its device on an STA thread of its own; `Attach` / `Detach` on any thread; claims counted under the
  registry lock: `Acquire` waits for the open, up to 10 s, and holds the host until the input is detached or
  `Release`d). A host closes when nothing holds it and the show does not run; a new host of the same device opens
  only after the old one closed it. `IsShowRunning` is set by `PlayerWindow.StateChangedHandler` from
  `IAudioManager.IsActive`.
- `AudioChannelLibrary/Sample providers`: `DeviceMixer` (`ISampleProvider` and `IWaveProvider`; the device's byte
  buffer gets one cached float view; inputs and a deduplicated meter table published as immutable arrays, changes
  under a lock of their own, no lock on the audio thread; sums, clamps with NaN -> 0, counts overs per device channel,
  adds level and clip count once per output meter; `ITestDataWriter` records the whole device stream under the host's
  first output), `DeviceInput` (one per sound per device; `AddLink` / `AddSource` build reader -> `SincResampler` when
  the rate differs -> `VolumeProvider(isMixed)`; Play / Pause / Stop / Seek latched at the start of a read for all
  links; ends when every link played out or after a stop has faded; `Ended` on a pool thread after the host detached
  it), `SincResampler` (WDL sinc, `SincTaps` 64). `VolumeProvider` with `isMixed`: no clamp, no level, no test data.
- `NAudioPlayer`: the links on hosted outputs grouped by device key, one `DeviceInput` per device (`AddInput`); the
  other outputs as before. Position read back from `PendingSeekTicks`; Stop / Dispose stop the inputs, which leave the
  mix after the fade; `CloseUnsafe` detaches before disposing the readers; an input's end or device failure is handled
  like a device player's stop.
- Test tone: on a hosted output a `DeviceInput` with a `SignalGenerator` at the device rate, set up on a pool thread;
  both paths use a live coefficient generator (`TestSoundCoefficientGenerator`), so volume edits are heard while it
  plays (review finding 8). The voice feedback goes through `NAudioPlayer.PlayUnsafe`, hence the host too.
- Failures: open failure -> the sound's message per link ("cannot be opened"); a device error while open -> every input
  ends with it, the host closes, one message-list line per device and show ("The output device of 'X' stopped: ...");
  an ASIO `DriverResetRequest` reopens the device with the same mixer (ASIO4ALL sent one 0.2 s after a start once);
  more than 3 resets in 10 s count as a device error (a changed format reopens with a new mix since the follow-ups).
- `OutputLevelMeter.ClippedSamples` / `ResetClipping` (reset when the show starts or ends), `OutputLevelReader.IsClipped`
  (not yet shown by the level bar). `AudioOutputInterfaceBase`: `IsHostable` (ASIO True), `GetDeviceKey` (moved from
  `OutputWarmUp`), `GetHostFormat`, `IsDeviceInUse` (not saved; the button rule changed with decision 9).
  `AsioAudioInterface`: `Channels` follow the chosen driver; host format = the driver's current rate (read by
  reflection from `AsioOut`'s private `driver`, NAudio 2.4) and all its output channels.
- Setting "One stream per sound (fallback)" (`AppConfiguration.OneStreamPerSound`, user setting, default off; Audio
  output tab): `OutputDeviceHosts.IsOneStreamPerSound` makes `IsHosted` False: ASIO as before stage 1.
- No `.tpl` change. Tests: `DeviceMixerTest`, `SincResamplerTest`, `OutputDeviceHostTest` (category "Output mixer").
- ASIO4ALL, silent (`C:\Temp\next-player\output-mixer\round2\harness\AsioHost.cs`, results in `round3`): two files
  through two `NAudioPlayer`s on the driver's two channels share one host and one `AsioOut` (mixer 2 inputs x 2 links),
  the recording of the mix shows both channels start in the same frame and the sum exact; after the files end the host
  closes and a second process opens and plays the driver. ASIO4ALL also let a second process open and play while the
  host held it. The driver's first buffer comes 0.5-0.8 s after the open returned (1.2 s on the first open of a
  process): a show's first sound on ASIO starts that much later (held, not cut) unless the show start opened it.

Stage 1's fallback setting "One stream per sound" was removed in stage 2 (decision 8).

## Stage 2 as built

- Every output type is hosted (`IsHostable`, `IsHosted` gone). `NAudioPlayer` groups all links by device key, one
  `DeviceInput` per host; without a registered `IOutputDeviceHosts` the open fails. The per-link device players, the
  test tone's own player and `OutputKeepAwake` are removed. `VolumeProvider`'s stand-alone mode (`isMixed` False: clamp,
  level, test data) is used by no production path now, only by the `AudioOutputTest` suite; it goes with stage 3's split.
- Formats: `AudioOutputInterfaceBase.GetHostFormat` = the mix format of the output's Windows endpoint
  (`FindEndpointId`, `EndpointLookup.GetMixFormat`), fallback 44.1 kHz and `Channels`; `CreateHostFormat`: plain IEEE
  float up to two channels, `WaveFormatExtensible` (float, the endpoint's speaker mask, read from the native layout by
  `EndpointLookup.GetChannelMask`) above. ASIO stays plain float at any channel count: NAudio's `AsioOut` picks its float
  converters by `Encoding = IeeeFloat` and would treat an extensible format as integers (IL of `SelectSampleConvertor`).
  `DeviceMixer` accepts plain and extensible float. WASAPI `DeviceId` and DirectSound `DeviceGuid` set `Channels` from
  the endpoint's mix format (also at load: the setter runs after the saved `Channels`); unknown endpoint: kept.
- Latency: Wave Out by the per-computer setting "Wave Out buffer" (section "Wave Out buffer setting" below; stage 2
  had a saved `WaveOutAudioInterface.Latency`, default 100 in 3 buffers); WASAPI and
  DirectSound default 50 for new outputs, saved values kept. NAudio's DirectSoundOut reads half buffers of the latency
  each: at 50 it queues up to 100 ms (measured reads of 50 ms).
- Show start (decision 1): `IsShowRunning = True` opens a host per device of the enabled outputs; a sound of the show
  (`Acquire(physical, isShowSound:=True)`, files only) waits for its own device (10 s) and then for the other hosts the
  show start is still opening, until `OutputDeviceHosts.ShowStartWait` after its call (a user setting since the
  follow-ups); a failed open does not hold it.
  A show sound acquired before the show start (the window sets `IsShowRunning` after the start was applied, so the
  first sound usually comes first) opens the environment's devices itself, and they stay open until the window sets
  `IsShowRunning` either way (otherwise the failure of the sound's first device would close the others it just opened);
  `Release` closes all idle hosts when no show runs or starts. A device that failed at the show start is tried again by
  the sound that needs it.
- Keep shared devices open (decision 3): setting `KeepOutputsAwake` (name kept), label "Keep shared devices open between
  shows" -> `OutputWarmUp.Run` -> `IOutputDeviceHosts.KeepsSharedDevicesOpen` + `Refresh(isDevicesChanged)`. Kept: the
  hosts of the enabled shared outputs (never ASIO), opened at once, not closed by `CloseIfIdle`. `Refresh` (environment,
  playlist, channel or device change, debounced 500 ms on a pool thread) closes idle hosts no enabled output uses, opens
  what is needed now, renews the kept hosts after a device change (not during a show), skips devices that failed until
  the devices change or a show starts / ends. `OutputWarmUp` keeps only the first-open warm-up of shared devices that no
  host holds (`IsDeviceInUse`), and none while the setting keeps them open.
- Resampling (decision 5): user setting `ResamplingQuality` (`ResamplingQualities` High = 64 taps, Fast = 16), row
  "Resampling quality" on the Audio output tab with "in use now" beside it (`AppConfiguration.OutputHosts.IsResampling`,
  notifying: an input with a resampler is attached); one message-list line per device and show the first time a sound
  is resampled ("Sounds at 44100 Hz are resampled to 48000 Hz for the output device of 'X'."), not for the voice
  feedback. The message list has no information level: it goes through `LogAudioError` like the clipping warning.
- The test tone stops (button inactive) when its device fails to open or fails while it plays.
- The mixer's `ITestDataWriter` records only the frames the playing inputs wrote (a provider's own recording had that
  shape), so the exact-stream playback suites run unchanged through the hosts.
- `OutputLevelLog.ReadLevels` (public, the smoke tests' line format unchanged) reads the mixer-fed meters.
- Measured silently (`C:\Temp\next-player\output-mixer\round4`, every buffer zeroed before the device): all Wave Out,
  DirectSound and WASAPI endpoints mix at 48 kHz stereo float; plain and extensible float open on all three APIs
  (`probe.txt`). Through the hosts (`real\run-*.txt`): a 44.1 kHz file on two channels with a 10 ms link delay on the
  second starts exactly 480 frames later on every type; reads Wave Out 34 ms, DirectSound 10-50 ms, WASAPI 10 ms; the
  device is released after the files end. Show start with two WASAPI devices: the first show sound waits 650 ms in a
  fresh process, 120 ms later (`real\showstart.txt`); keep-open opens, keeps after a sound, renews and releases
  (`real\keep.txt`).

## Follow-ups as built (user decisions of 2026-12-29 evening)

- First-sound wait: user setting `ShowStartWaitMilliseconds` (default 1500, 0..5000, step 100; 0 = a sound waits only for
  its own device), row "Longest wait for the other output devices" on the Audio output tab; `AppConfiguration` ->
  `OutputDeviceHosts.ShowStartWait` (Shared, clamped). It is a maximum: the sound starts as soon as the devices are open.
- ASIO control panel (decision 9): the button stays enabled. While an open host holds the driver,
  `IOutputDeviceHosts.ShowControlPanel(output)` opens the panel on the host's thread (`AudioOutputInterfaceBase.
  ShowControlPanel(player)`, ASIO: `AsioOut.ShowControlPanel` = the driver's `controlPanel()`, no state check in NAudio
  2.4); otherwise the driver is loaded for the panel as before. A reopen or close asked while the panel call is on the
  host's stack (a modal panel pumps the host's messages) waits until it returns. A reopen at another rate or channel
  count makes a new mix (`OutputDeviceHost.ReplaceMixer`): the sounds of the old mix end with "The output device changed
  to N Hz ...", the next sounds play at the new rate; an input made for the old format is refused by `Attach`. A host of
  a device Windows does not share (ASIO) asks its driver for its rate every second (`GetHostFormat`) and reopens on a
  change: NAudio 2.4 answers the driver's "is kAsioResetRequest supported?" with no (and fires its reset event, which
  is the "reset 0.2 s after a start" seen with ASIO4ALL), and turns `sampleRateDidChange` into no event, so a driver
  may change its rate without a reset request. Built and unit-tested with test doubles; how ASIO4ALL's panel behaves
  (modal or not, whether it resets or only changes the rate) is reasoned, not tried (it would show a window).
  `IsDeviceInUse` stays (the warm-up skips held devices); the "in use" tool tip is gone.
- Clipping (decision 10): `OutputLevelMeter.IsClipped` is True while samples above full scale were counted within
  `ClipHoldMilliseconds` (1500, the level bar's peak hold), then False by itself; `ClippedSamples` (reset at show start /
  end) drives the message, once per output and show. The message names what was playing on the output in the read
  that clipped ("Physical channel 'L' is clipping while 'A', 'B' play: ..."; at most 3 names, then "..."): the mixer hands the
  meter the input array of that read (no strings on the audio thread), the registry's 500 ms timer turns it into the
  inputs' names (`DeviceInput.Name` = the playlist item, "Test tone", "Voice feedback").
- Clipped outputs of the show: `IOutputDeviceHosts.ClippedOutputs` (`ReadOnlyCollection(Of ClippedOutput)`, notifying,
  replaced at each change, emptied at show start / end and by `ClearClipping`, which also restarts the meters' clip
  counts and the once-per-output message, so an output that clips again is listed and reported again): `Output`
  (`AudioPhysicalChannel`: `Channel`, `Description`), `ItemNames`, `ItemText` (as in the message).
- Sample rates for the user (to resample files outside when needed): `AudioOutputInterfaceBase.DeviceSampleRate`
  (notifying, not saved, 0 = unknown or missing): the open host's rate (also after a reopen), else
  `ReadDeviceSampleRate()` read by `IOutputDeviceHosts.Refresh` (shared outputs: the endpoint's mix format; ASIO: the
  rate the driver had when the player last loaded it - listing, control panel, host -, never loading it for this).
  Files: `PlayerActionFile.FileSampleRate` / `FileChannelCount` (notifying, not saved, 0 = not known), read after every
  `AfterLoad` in the background (`AudioFileFormatProbe`, one thread, `IInputStreamProvider.ReadFormat`: the file's
  header, not into the cache), applied on the UI thread. No `.tpl` change.
- Playlist switch (bug): New and a successful Load empty the file cache and the waveform caches together
  (`PlaylistCaches.Clear`), so the new playlist's rows compute their waveforms again, which reads their files into the
  cache; before, a playlist whose waveforms were still cached read no file and the cache stayed empty. A failed load
  keeps the open playlist's caches.

## On screen (views of the follow-ups)

- Level bar (`Skins/LevelBarControl.xaml`): while `IsClipped`, a post at the 0 dB end in the attention colour, 8 DIP
  wide, from 2 DIP above the box to the control's bottom, set off from the bar by a 2 DIP gap in the window colour
  (tells it from the 4 DIP full-scale marks in "Black and white"); no frame.
- Main window, right of the playlist clock (`ClippedOutputsMark`, `ClippedOutputsText` in `PlayerWindow.xaml`; the
  clock grid is star / Auto / star, so the clock never moves): hidden while `ClippedOutputs` is empty; otherwise
  `EffectTargetsWarningImage` and "Clipped: 2 Left, 4 Sub" in `FailedTextStyle` (at most 3 outputs, then "...";
  descriptions over 12 characters cut; number and description kept on one line), wrapped and trimmed within the
  clock's height at the pane's minimum width. The tool tip (also the automation help text) lists every output with
  what played on it. `ClippedOutputsTextConverter`. At its right end a 17 DIP clear button (`ClearClippingButton`,
  `SquareImageButtonStyle` with `ClearImage`, the cross of the message list's clear button; tool tip "Clear the clipping
  indicator"; not focusable, always enabled; routed `ClearClippingCommand` -> `IOutputDeviceHosts.ClearClipping`); it
  goes with the mark. At the window's minimum the text gets 22 DIP less and wraps sooner; the clock never moves.
  Checked live (pause, clear: gone and stays gone; resume: back within the 0.5 s check; reset: gone; the playlist row
  kept the focus). The message list drops a repeated warning equal to its last line, so a clip after a clear may show
  only in the mark.
- Sample rates: "Device sample rate" row in the physical channel window ("General"; "unknown" for 0); the file
  editor shows "44100 Hz, 2 channels" beside the file name, hidden while not read. `SampleRateTextConverter`. No
  mismatch warning.

### Checked audibly on ASIO4ALL (2026-12-30, `C:\Temp\next-player\output-mixer\round7`)

Tones at or below -20 dBFS through the driver (44.1 kHz, 512-frame reads); the evidence is the `ITestDataWriter`
recording of what the mixer handed the driver (harness `round7\harness\Round7.cs` on the real classes), and in the
real player (`round7\B`, a `-Copy` run of the smoke's block 1 on two ASIO outputs, tones at 1/8) the level log.

- Two players on the two channels: same start frame, levels exact (0.100000 / 0.050000), no other tone in either
  channel; the same for one stereo file through two links.
- A 48 kHz file resampled to 44.1 kHz: frequencies exact; High -0.000 / -0.001 / -0.006 dB at 1 / 10 / 16 kHz,
  residual 120 / 84 / 76 dB below; Fast +0.003 / +0.051 / -0.318 dB, aliases 45 dB below.
- Start, pause, resume, stop of a cosine starting at its crest: the largest sample step at each transition 0.999 x
  the tone's own; fades 29 ms (blend) and 15-16 ms (stop fade, 5 to 95 %); the pause is exact silence.
- `Channels 3.wav` / `Channels 4.wav` with ticks per output: every gain per file channel and output equals the link
  law to 5 digits (residual about 149 dB below the signal), alone and with all tones at once.
- Two loud tones on one channel: 4619 samples counted above full scale, the warning names both items,
  `ClippedOutputs` lists the output and empties at the show end; the driver got the mix attenuated after the count.
- First sound: 1.23 s after the open in a fresh process (open 0.49 s, then the driver's first buffer 0.74 s), 0.69 s
  after a reset, 15 ms when the show start had opened the driver; released 0.1-0.3 s after the show end.
- Real player: all plateaus of A to E as the smoke expects (x 1/8), no clipped mark, "Device sample rate" 44100 Hz,
  no log error, no crash, the reset silent 0.5 s after the call; the first show sound came 1.03 s after its start
  (ASIO's first open, held, not cut). No resampling line (the tones are 44.1 kHz like the driver).

### Listening checks left for the user

- A show on each output type (Wave Out, DirectSound, WASAPI; ASIO4ALL is measured above, not judged by ear): sounds
  start, pause, resume, stop without clicks; two outputs of one device in time; a 44.1 kHz file on a 48 kHz device
  sounds unchanged at High, and the highest notes slightly duller at Fast.
- The first sound of a show: how long after "Next" it starts (opens all devices; up to the setting, 1.5 s, for a slow
  other device).
- ASIO4ALL: the control panel opened while a show runs; a rate changed there (the sounds on it end, the next ones play
  at the new rate).
- A wireless or USB device with "Keep shared devices open between shows" on and off: the beginning of the first sound.
- Unplugging a device during a show: its sounds end with one message, the others go on.
- The test tone and the voice feedback on each type.

## Stages 3 and 4 as built (one reader per file per device)

Where the plan's text and the code differ: the plan names a ring buffer and an allocation check through
`AppDomain.MonitoringTotalAllocatedMemorySize`; the history is a sliding linear buffer (no modulo in the inner loop, zeros
before the stream start for free) and the check uses `GC.GetAllocatedBytesForCurrentThread` (in the 4.8 runtime: exact
per thread, blind to the other threads of the test run).

- `DeviceInput` gets its source at construction (`New DeviceInput(format, name, reader As WaveStream)` for a file,
  `New DeviceInput(format, name, source As ISampleProvider)` for the test tone) and one `AddLink(info, physical, link,
  isReporting)` per link, which returns the link's `LinkWriter`. `NAudioPlayer` creates one reader per device (the
  duration probe keeps its own short-lived stream), the input owns it (`DeviceInput.Reader`: position, dispose after
  the detach).
- `InputSource` (Friend): reader -> `ToSampleProvider` -> `SincResampler` when the rates differ, read once per device
  read into the history; the pause / resume / stop fade (one gain per frame for all links), the hold after a fade, the
  delayed rest after the end (the longest delay of all links), the seek (reader and resampler; the history is kept, as
  before). History: frames of the source channels, `MaxDelayMilliseconds` of zeros before the first frame, the current
  read written after the history; when the next read does not fit, the last second slides to the front (`Array.Copy`).
  It grows only when a device read is larger than any before (the buffers are sized for the mixer's largest read at
  `Prepare`).
- `LinkWriter` (Public; what `VolumeProvider` was per link): listens to the link, the output and the playback
  information, takes new coefficients under its lock as before, blends and glides with preallocated coefficient sets
  (`CoefficientSet`: delays, source counts, volumes in flat arrays; the per-frame transition computed in place with the
  same arithmetic as `ChannelModifierCollection.Transition`), reads the history at its delays (whole frames, or two
  frames while a blend moves a delay) and adds its output channel straight into the mix, times the source's fade gain.
- Outputs of one file on one device are sample-synchronous by construction: one read position, one fade, one seek, one
  end. The arithmetic per sample is that of `VolumeProvider` (same order of the operations), so the samples equal the
  stage 2 chains.
- No allocation on the audio thread after the first reads: no LINQ, closures, boxing, list growth or new arrays in
  `DeviceMixer.Read` -> `DeviceInput.Read` -> source and writers; left: an input that ends queues one pool work item
  (as before), a reader that fails logs, NAudio's MP3 decoder allocates per frame (outside the player's code).
- Stage 4 falls out: `VolumeProvider`, `DelayedBuffer`, `DelayedBufferItem` and `DeviceInputPart` are removed; the
  stand-alone provider of the `AudioOutputTest` suite becomes the test helper `TestLinkProvider` (one `DeviceInput` with
  one link, read like a device of the output's channels: clamp, level and test data as the old stand-alone mode), so the
  old suite runs on the new code unchanged in its assertions; the `DelayedBuffer` tests become tests of the history.
  The constants (`DefaultBlendMilliseconds`, `DefaultFadeMilliseconds`, `MaxBlendMilliseconds`, `MaxDelayMilliseconds`)
  move to `DeviceInput`.
- Behaviour kept on purpose: a reader that fails ends the input (now one message per input, before one per link).
- Measured (`C:\Temp\next-player\output-mixer\round10`): the mix of a show-like load (8 stereo 16-bit files on the 4
  channels of one 48 kHz device, link delays 0 / 3 / 7.5 / 12 ms, one file at 44.1 kHz, one with a gliding effect) is
  bit-identical to stage 2's for the first 10 s (`cpu\build-run.ps1`); its cost fell from 68-75 % to 12.4-14 % of one
  core (30 s of audio in 20.4-22.6 s before, 3.7-4.2 s after; x86 Debug build), the allocation from 1.16 MB per 10 ms
  read (660 gen-0 collections in 30 s) to none after the first reads. Silent device checks (Wave Out, DirectSound,
  WASAPI shared, ASIO4ALL; `devices\`): the second link's 10 ms delay starts exactly 480 frames later on every shared
  type, ASIO's two channels in the same frame with the exact sum, read sizes as in stage 2 (34 ms, 10-50 ms, 10 ms,
  512 frames), the ASIO reset reopens, every device released after the show's end. Audible ASIO4ALL harness (all six
  items of `Round7.cs`, `audible\audible.txt`): the figures of round 7 to the digit (levels 0.100000 / 0.050000 with
  no crosstalk, gains per file channel equal to the link law, High -0.006 dB / Fast -0.318 dB at 16 kHz, fades 29 ms
  and 15-16 ms, 4619 clipped samples named, first sound 0.79 s fresh / 12 ms after a show start, release 80-280 ms).
  UI smoke (`round10` to `round13`; UI Automation on the desktop was 10 to 50 times slower than in the baselines, so
  several scenarios timed out and were rerun): S1 to S6 pass (S2, S6 in a rerun; cache size and devices as in the
  baseline), S8 to S20, S22 and S30 pass, S7 and S23 to S25 lost their presses to timeouts. S21 and S26 to S29 fail on
  their numbers, as stage 2 would: S21's expectations predate "fixed to channels" = 1 per output (12-29), and the four
  outputs of `Output levels 3.tpl` share the two channels of one device, whose meters read the mix since stage 2
  (front left + back left = 0.5 + 0.25 = 0.75; front right and the 500 ms delayed back right cancel the 441 Hz tone to
  0). The expectations of those scenarios are to be redone (Backlog).

## Device threads raised (user decision, 2026-12-30)

- `DeviceThreadPriority` (AudioChannelLibrary, `Output hosts`): what NAudio's device players read (`OutputDeviceHost.
  StartDevice` wraps the mixer for `WaveOutEvent`, `DirectSoundOut`, `WasapiOut`, `AsioOut`; test players read the
  mixer directly). The first read of a thread registers it with MMCSS "Pro Audio" (`AvSetMmThreadCharacteristics`; on
  refusal `ThreadPriority.Highest`); a thread found at Highest or above is left alone; then a read only compares the
  thread id (no allocation). `ReleaseDevice` reverts after the device is disposed (`Restore`: MMCSS accepts the revert
  from another thread, probed in `round22\mmcss`; a managed priority is set back through the `Thread`). One log line
  per device open ("Output device of 'X' (WaveOutEvent): pool thread raised to MMCSS 'Pro Audio' (priority 0 -> 15)").
- Found per type (silent device checks, `round22\devices`): Wave Out reads on a thread pool thread (NAudio queues its
  playback loop), raised and restored; DirectSound and WASAPI (shared) on NAudio's own normal-priority threads, raised;
  ASIO4ALL calls on its driver's thread, already at 15 (time critical): left alone. NAudio registers no thread with MMCSS
  itself (IL of 2.4). All four still play (link delay exact, 480 frames) and release the device.
- A/B under 64 busy threads on 16 processors (`round22\starve`, `Starve.cs`: zeros through a real `WaveOutEvent` /
  `WasapiOut`, audio read per wall time): WASAPI 50 ms 91 -> 98 % (worst lateness 520-700 -> 125-150 ms); Wave Out
  100 ms / 3 66 -> 79 % on average, spread 52 to 96 %; Wave Out 300 ms / 2 95 % plain, 101 % raised. Wave Out's buffer
  completions pass through winmm's own threads, which stay at normal priority, so the raise alone does not make the
  100 ms Wave Out output sturdy: the latency question stays open (Open questions).

## Wave Out buffer sizes measured (round 24, 2026-12-31)

- NAudio's `WaveOutEvent`: `NumberOfBuffers` buffers of `ceil(DesiredLatency / NumberOfBuffers)` ms each (IL of `Init`);
  `Play` fills all of them, then each completed buffer is read again. Queued audio = the whole latency; a change (start
  on a running device, pause, volume) is taken by the next read and waits behind the buffers still queued: (N - 1) to N
  buffers. 100/3 = 3 x 34 ms, 200/2 = 2 x 100, 200/3 = 3 x 67, 300/2 = 2 x 150.
- Silent harness `C:\Temp\next-player\output-mixer\round24` (`Lat.cs`, `run.ps1`, `analyze.ps1`, `results.csv`,
  `result.txt`): zeros to the Realtek speakers at 48 kHz float, the device position polled every ms; 6 interleaved
  rounds of 6 s per variant, without load and under 64 busy threads (16 processors), plain and raised
  (`DeviceThreadPriority` of 3f9ccd9). "Played" = device position advance / wall time.

| Variant (raised) | Played, no load | Played under load, mean (min..max) | Change to device, mean (min..max) |
| --- | --- | --- | --- |
| Wave Out 100/3 | 100 % | 90.4 % (83.9..96.0); plain 42 % | 84 ms (61..102) |
| Wave Out 200/2 | 100 % | 96.0 % (94.4..97.7); plain 83 % | 149 ms (96..200) |
| Wave Out 200/3 | 100 % | 93.4 % (87.2..96.5); plain 67 % | 166 ms (130..201) |
| Wave Out 300/2 | 100 % | 89.9 % (71.6..99.7); plain 92 % | 224 ms (146..300) |
| WASAPI shared 50 | 100 % | 99.7 % (98.8..100.0) | 71 ms (65..76), engine included |
| DirectSound 50 | 100 % | 63.0 % (54.2..70.6), stalls of 2-3 s | 50..100 ms (reads of 50 ms) |

- Wave Out's position counts what winmm handed on; WASAPI's clock includes the engine and the hardware (about 25 ms
  more), so add about 25 ms to the Wave Out delays for "heard". The 30 ms start blend and the 20 ms pause fade keep
  their shape; they start that much later. Without load 100/3 plain had an under-run in 2 of 6 runs; no other Wave Out
  variant had one. The first open of a device (Play to the position moving) does not depend on the size: 36-43 ms
  without load, 600-760 ms under load.
- Effects glide over Max(30 ms, the 100 ms tick, 2 x the read): 100 ms at 100/3, 134 at 200/3, 200 at 200/2, 300 at
  300/2. `InputSource.IsFadedOut` waits twice the largest read of silence ("a device holds at most two reads"): with 3
  buffers the device still holds the read with the end of the fade then (not a problem while a show holds the device).
- Trust: 6 runs per variant; under load the runs spread by 2 to 28 points, so only large differences count. Raised
  beats plain for every Wave Out size but 300/2; 200/2 raised against 100/3 raised is a clear gain (Welch t about 2.6),
  200/2 against 200/3 or 300/2 is within the noise. Round 22 had found a smaller gain of the raise for 100/3 (66 -> 79 %).

## Wave Out 150 and 250 ms, and ASIO4ALL (round 25, 2026-12-31)

- Same method (`C:\Temp\next-player\output-mixer\round25`: `Lat.cs` with an `asio` mode, `run.ps1`, `table.ps1`,
  `table.txt`, `results.csv`), build of `NextPlayer\bin\Debug` as of 2026-12-30 18:55 (`DeviceThreadPriority`
  included), 8 interleaved rounds, all raised except the 100/3 reference; ASIO4ALL last in each block. ASIO has no device
  position: "played" is the read rate, its change delay = the wait for the next callback + the output latency the
  driver reports (891 frames = 20.2 ms here; 512 in a single earlier run), inferred, not measured at the device.

| Variant | Read / queued | Played under load, mean (min..max) | Runs with an under-run (load) | Worst lateness (load), mean (max) | Longest silence (load), mean (max) | Change delay, no load, mean (min..max) | Effect glide |
| --- | --- | --- | --- | --- | --- | --- | --- |
| Wave Out 100/3 plain | 34 / 102 ms | 51.7 % (33.6..60.4) | 8 of 8 | 2909 ms (4017) | 324 ms (453) | 84 ms (60..102) | 100 ms |
| Wave Out 100/3 (today) | 34 / 102 ms | 90.8 % (76.4..96.9) | 8 of 8 | 425 ms (1013) | 142 ms (529) | 84 ms (60..102) | 100 ms |
| Wave Out 150/2 | 75 / 150 ms | 87.6 % (43.2..99.9) | 8 of 8 | 600 ms (3008) | 221 ms (561) | 111 ms (66..150) | 150 ms |
| Wave Out 150/3 | 50 / 150 ms | 94.2 % (89.3..97.8) | 8 of 8 | 234 ms (704) | 171 ms (310) | 124 ms (58..190) | 100 ms |
| Wave Out 200/2 | 100 / 200 ms | 96.0 % (90.3..99.4) | 5 of 8 | 140 ms (687) | 115 ms (186) | 149 ms (95..200) | 200 ms |
| Wave Out 250/2 | 125 / 250 ms | 94.5 % (76.2..99.8) | 3 of 8 | 144 ms (922) | 192 ms (530) | 186 ms (117..250) | 250 ms |
| Wave Out 300/2 | 150 / 300 ms | 96.4 % (86.0..99.8) | 3 of 8 | 142 ms (935) | 141 ms (387) | 224 ms (146..300) | 300 ms |
| ASIO4ALL 512 frames | 11.6 ms / driver 20.2 ms | 100.4 % (reads), no late read | 0 of 8 | 0 | read gap max 14 ms | 26 ms (20..33), inferred | 100 ms |

- Noise: rounds 7 and 8 were worse for every variant (the user's player warmed devices up at 01:00, the desktop locked
  at 01:03), so the variants were compared per round against 100/3 raised: 200/2 +5.2 points (paired t 2.8), 300/2
  +5.6 (t 2.2) are outside the noise, modestly; 150/3 +3.4 (t 1.5), 250/2 +3.7 (t 1.4) and 150/2 -3.2 (t -0.6, one run
  at 43 %) are not. No pair among 150 to 300 ms differs beyond the noise in "played"; the 2-buffer sizes from 200 ms
  had fewer runs with an under-run (3 to 5 of 8 against 8 of 8) and a lower worst lateness. The raise again counts most
  (100/3 plain -39 points, t -20). 150 ms buys nothing measurable over 100/3; 200/2 stays the best Wave Out choice
  (96.0 % in both rounds). Without load only 150/3 had an under-run (1 run of 8).
- Under load a fresh Wave Out open takes 0.5-0.7 s to sound at every size; without load 32-40 ms. Change delays under
  load (mean / max): 100/3 93 / 387, 150/2 142 / 711, 150/3 128 / 369, 200/2 156 / 590, 250/2 195 / 488, 300/2
  230 / 570 ms. Add about 25 ms to the Wave Out figures for "heard" (engine and hardware, see round 24).

## Wave Out buffer setting (user decision 2026-12-31)

- Setting "Wave Out buffer" (per computer, `WaveOutBufferMilliseconds`, default 200): a drop-down on the Audio output
  tab between "Longest wait for the other output devices" and "Resampling quality" (label left, value and "ms" in the
  group's columns), items 100 and 200, automation id `WaveOutBuffer`, tool tip "Larger: fewer gaps when the computer
  is busy; changes are heard about 65 ms later. Applies when an output device is next opened". The table
  `WaveOutAudioInterface.sBufferCounts` gives the parts: 100 ms in 3 (reads of 34 ms), 200 ms in 2 (reads of 100 ms);
  another value (a hand-edited `user.config`) counts as 200 (`CoerceBufferMilliseconds`, also the dependency property's
  coerce). A third size is one more entry there.
- Flow: `AppConfiguration.WaveOutBufferMilliseconds` -> `WaveOutAudioInterface.BufferMilliseconds` (shared, any thread)
  -> `CreatePlayer` (`WaveOutEvent.DesiredLatency` / `NumberOfBuffers`), i.e. when a host opens its device. "Next
  opening" in practice: the first sound or the show start after the reset (hosts close when the show has ended and
  nothing plays), the warm-up, a device change. With "Keep shared devices open between shows" the change also asks
  `OutputWarmUp.RequestRenew`: kept hosts that no sound holds reopen at once when no show runs; during a show they are
  left (and keep the old size until the next renew: a device change or a restart). A change during playback is safe:
  nothing reads the setting on the audio thread, a running device keeps its buffers.
- `.tpl`: `WaveOutAudioInterface.Latency` is removed. Files of the stage 2 / 3 builds hold
  `<AudioInterface xsi:type="WaveOutAudioInterface"><Channels>2</Channels><DeviceNumber>-1</DeviceNumber><Latency>100</Latency></AudioInterface>`;
  the serializer skips the unknown element (no handler is registered), so they load; a saved file has the same element
  without `<Latency>`. An earlier build of this branch reads such a file with its default 100; the released 2.x player
  never knew the element. Tests: `WaveOutAudioInterface_SavedLatency_IgnoredAndLoads`, `_Serialized_NoLatency`.
- Held reads (the Backlog's "two reads" assumption, fixed with it): `DeviceMixer.HeldReads` (set by the host from the
  device player, `OutputDeviceHost.GetHeldReads`: Wave Out's `NumberOfBuffers`, else 2) reaches each input at attach
  (`DeviceInput.Prepare(maxFrames, heldReads)`); `InputSource.HeldFrames` = held reads x largest read. A stop or pause
  counts as faded out after `HeldFrames` of silence, and an effect glide lasts at least `HeldFrames`. Per type: Wave
  Out its buffers (3 or 2: `WaveOutEvent` refills each completed buffer, after a stall all of them back to back);
  WASAPI shared 2 (it holds at most its buffer, which is its largest, first read); DirectSound 2 (two halves);
  ASIO 2 (double buffer, one callback per half).
- Glide of an effect step = Max(blend 30, tick 100, `HeldFrames`): Wave Out 200/2 200 ms, Wave Out 100/3 102 ms,
  WASAPI 50 100 ms, DirectSound 50 100 to 200 ms (200 when the input saw the first fill), ASIO 100 ms. The help pop-up
  (`OutputTimingHelp`) has two Wave Out rows (200 ms buffer: about 175 ms, short gaps now and then when very busy;
  100 ms: about 110 ms, gaps when very busy) and says "Effect curves are smoothed over about 100 ms (200 ms on Wave
  Out with the 200 ms buffer)".
- Real device, silent (`C:\Temp\next-player\output-mixer\round30\device-100`, `device-200`; the skill's `SharedHost.cs`
  with a buffer argument): Realtek speakers at 48 kHz (resampled from 44.1). 100: the device read 34 ms (1632 frames)
  every 32 ms (28 to 40), mixer held reads 3; 200: 100 ms (4800 frames) every 100 ms (91 to 105), held reads 2. Both:
  link delay exact (480 frames), files ended, device released 60 to 80 ms after the show's end.
- Screens: `round30\Audio-output.png` (dialog 1202 DIP), `round30\narrow\Audio-output.png` (480 DIP, the default width;
  the dialog has no smaller minimum): the row lines up with its group.

## Timing of changes (code as of ee72f74)

- "Blend of a start or a manual change" (`VolumeBlendMilliseconds`, default 30, `DeviceInput.vb:44`): the first read of
  a link blends from silence (`LinkWriter.Write`, `LinkWriter.vb:336-338`), and every change without an effect glide
  (manual volume `PlayerActionFile.vb:169` -> `SetEffectiveVolume(Nothing, ..)` -> glide 0; mute, balance, X/Y/Z,
  position mode, channel; a link or output edit) blends over it (`GetChangeFrames`, `LinkWriter.vb:546-552`).
- "Fade of pause and stop" (`StopFadeMilliseconds`, default 20, `DeviceInput.vb:51`): raised-cosine fade of the whole
  input, all links at once (`InputSource.ComputeFade`, `InputSource.vb:433-450`): pause and stop fade out, resume fades
  in from 0 (`InputSource.Read`, `ComputeFade` with target 1). It never touches effects.
- Effect glide: an update by a running effect (`SetEffectiveVolume` / `SetEffectivePosition` with a sender,
  `PlayerActionFile.vb:473`, `:571`) sets `GlideMilliseconds` = `EffectStepMilliseconds` = the playback tick
  (`AppConfiguration.vb:184-187`, default 100 ms, `:155`); the writer glides over Max(blend, glide, 2 x the largest read
  of the input) (`LinkWriter.vb:549-551`). So the 30 ms blend is only a floor for effects (it counts when set above the
  tick); the 20 ms fade has no part in it.
- A link or output edit takes `AudioPlaybackInfo.GlideMilliseconds` as the file's last `SetPlaybackInfo` left it
  (`LinkWriter.vb:486`, `PlayerActionFile.vb:1299`): while an effect drives the file such an edit glides like an effect
  step (100 ms or more), otherwise 30 ms. Harmless; not changed.
- Both settings are read when a sound's input and links are made (`LinkWriter.vb:267-270`, `InputSource.vb:207-209`):
  a changed value applies to sounds started afterwards.
- Every change is taken at the start of the device's next read (`LinkWriter.Write` latch, `LinkWriter.vb:325-330`;
  `DeviceInput.Read` request, `DeviceInput.vb:443`) and is heard after the audio already queued: the change delay of
  the tables, then the blend, fade or glide runs.
- Per output type at today's settings (largest read -> glide; change delay): Wave Out 200/2 (default since the
  setting) 100 ms -> 200 ms; 149 ms (+ ~25 engine); Wave Out 100/3 34 ms -> 102 ms (3 held reads); 84 ms
  (+ ~25 engine). WASAPI shared 50: first read 50 ms, then ~10 ms -> 100 ms; 71 ms including the engine (round 24).
  DirectSound 50: reads of 50 ms, the first fill 100 ms in some runs -> 100 or 200 ms; 50..100 ms expected (its
  position is unreliable). ASIO: the driver's preferred buffer (ASIO4ALL 512 frames = 11.6 ms) -> 100 ms; 26 ms
  inferred; an interface at 256 / 512 frames and 48 kHz reads 5.3 / 10.7 ms and reacts in about 8-12 / 16-22 ms (half a
  buffer + one buffer + a converter offset; inferred) -> 100 ms.
- Whether the held reads (2, Wave Out's buffer count) are still needed: yes while effect values are applied at read
  boundaries. The mixer reads every
  input once per device read, so updates reach the stream in steps of whole reads, exactly as with the old providers;
  a device that returns two (Wave Out 100/3: up to three) buffers at once puts two reads between two latches, and a
  glide shorter than the gap holds (the staircase seen in the loopback before the glide). It only lengthens the glide
  for reads above half the tick (Wave Out 150/2 and larger, DirectSound's first fill); a longer glide costs lag, not
  smoothness. Shorter would need the effect value per stream position (computed on the audio thread from the play
  position) or a glide adapted to the frames between the last two latches; not planned.

## A loud file clipped after resampling (user report, 2026-12-30)

"НГ 2019.tpl", item 20 "Жёлтые - let it snow - plus" (parallel, `let it snow - plus.mp3`, volume 1.00003052, fixed to
channels) on the playlist's MC-ASPIRE environments ("Default", "Репетиции": two outputs on the two channels of Wave Out
device -1, links L only / R only, gain 1, output 1 phase reversed) was "resampled to 48000 and clipped". Measured with
the real `InputSource` / `LinkWriter` / `DeviceMixer`, silently (`C:\Temp\next-player\output-mixer\round22\clip`,
`ClipCheck.cs`, `clip.txt`):

- The file: MP3, 44.1 kHz stereo, 35.4 s; sample peak 0.999969 on both channels (full scale), 148 / 276 samples at
  full scale (runs of up to 3: a limited, slightly clipped master), RMS -11.3 / -10.9 dBFS; true peak (4x oversampled)
  +0.66 / +0.80 dBTP.
- The mix: on a 44.1 kHz device peak 1.000000, no sample above 1.0; on the 48 kHz device (the default endpoint's mix
  rate; the player resamples since stage 2, Windows did it before) +0.59 / +0.71 dB with High, 119 / 216 samples
  above 1.0 in 35 s; Fast +0.63 / +0.73 dB, 118 / 218. The meter counted exactly those samples.
- So the clipping is real: the resampler reconstructs the inter-sample peaks of a master that is at full scale. The
  volume 1.00003052 adds nothing measurable (no over without resampling); the gains, the link law and the indicator
  are right. Before stage 2 the file went to Windows at 44.1 kHz and the engine resampled it: the same peaks arose
  there and were clipped or limited by Windows, unreported (not measured).
- Options (nothing built): (a) leave it; the user lowers the item to 0.92 (-0.75 dB) or resamples the file to 48 kHz
  with 1 dB true-peak headroom outside; (b) the clipping message says when it is this case - every clipping input is
  resampled and the overshoot is under about 1 dB - and suggests lowering the item by 1 dB (the mixer would keep the
  largest sample before the clamp per output); (c) the indicator ignores overs below some level (hides small real
  clipping too); (d) headroom for resampled inputs (changes their level against the others); (e) a soft limiter at the
  mixer's output (against "no limiter", costs a little per sample, changes loud masters slightly). The user decided
  (2026-12-31): a per-computer setting, below.

## Keep resampled files below clipping (user decision 2026-12-31)

Setting "Keep resampled files below clipping" (per computer, Audio output tab, on by default): a file the mixer
resamples (file rate other than the device's mix rate) plays at most at its own no-clip volume, the lower of the item's
volume and 1 / its true peak. 100 % stays the maximum; a file at 80 %, a quiet file and a file at the device's rate
are untouched. Two files together can still clip (the indicator stays as it is); the link and panning law and "Set
max volume" are not changed; no marker on the volume bar.

- True peak = the peak of the curve between the samples, not of one resampler's output: the 48 kHz grid of a start at
  0 hits a transient at one sub-sample phase, a start at another position (start position, mark, seek) at another, so
  the resampler's own peak depends on where the file starts (round 27: "mack plus" 1.136 through the resampler from 0,
  1.156 as the curve's peak; "5 min plus" 1.038 / 1.078). Measured by 8x oversampling (Kaiser-windowed sinc, 16 taps,
  each phase normalised to unit gain) over every channel, max over channels; one value per file, independent of the
  device's rate and the resampling quality. Groups of 32 positions whose window cannot beat the running peak (window
  max x the filter's largest absolute sum) are skipped. The ceiling adds 0.1 dB for the resampler's ripple (Fast +0.05 dB
  at 10 kHz, round 7) and the oversampling's grid: ceiling = 1 / (true peak x 1.0116).
- When it is measured: in the background after the playlist load, for every file action whose file is reachable
  (`PlayerActionFile.AfterLoad`, also an added, dropped or replaced file), one file at a time on one thread below normal
  priority, the file read into memory (not into the playback cache) and decoded once; MP3, WAV, AIFF alike. Cost
  (round 27, x86, one core): about 1 s per 3 minutes of MP3, most of it decoding (a 206 s MP3: 0.9 s decode + 0.6 s
  measure; a 12 min MP3: 3.3 s). Kept in memory per file (path, last write time) for the whole process, over playlist
  changes, and in the playlist (below); a changed file is measured again. Measured whether the setting is on or not,
  so turning it on applies to the next start of every measured file.
- At play time `NAudioPlayer` takes the measured peak from the cache (no disk access) and gives it to each device's
  input; the input applies the ceiling only when it resamples and the setting is on (read when the input is made:
  sounds started afterwards). A file not yet measured plays without a ceiling (never a later start, never a step
  during the play); the log says so (Debug).
- Where: on the gain after the volume effects. Each link writer scales its coefficients by ceiling / effective volume
  when the effective volume (the item's volume through its effects, `AudioPlaybackInfo.Volume`) is above the ceiling,
  on the thread of the change (no change on the audio thread). The ceiling is a constant per file and device, so it is
  a plain flat top: an effect curve below it is untouched, above it holds at the ceiling, blends and glides run as
  before (no pumping, no steps). A static-only ceiling would let a fade-in above the item's volume clip again.
- Per device: only the device that resamples the file gets the ceiling; the same file on a device at its own rate
  plays as set. The reason for the ceiling is the resampler; two devices are two speaker systems whose levels are set
  apart anyway, and the difference is at most the file's overshoot (about 1 dB in the files seen).
- What the operator sees (user, 2026-12-31): the tool tip of the file editor's sample rate and channels text
  ("Playback control") gets a second line once the file is measured and its ceiling is below 100 %: "Volume held at or
  below 85.5 % when resampled, if "Keep resampled files below clipping" is on" (whether the setting is on or not, and
  whatever the device: the editor does not know which device resamples). Not measured or not held: the tool tip as
  before. Nothing in the message list. The log has one line per input when the ceiling is below 100 % ("'X' on the
  output device of 'Y' is resampled from 44100 Hz; true peak +1.26 dBTP; its volume is held at or below 85.5 %").
- The file's true peak is kept in the playlist, like the duration (user, 2026-12-31, reversing "not kept between
  sessions"): the peak is a property of the file at its own rate, not of the device. Valid while the file's last write
  time equals the saved `FileTimestamp`; a changed, replaced or missing file drops it and is measured again (a file whose
  place does not answer keeps it, as it keeps its duration). A file with a valid saved peak is not measured at load;
  its ceiling is known at once. A peak measured after the load marks the playlist modified, as a measured duration
  does (with auto-save on, it is written by the auto-save).
- `.tpl` format addition: `<TruePeak>1.1561</TruePeak>` (linear, `Single`, `XmlConvert` round trip) after
  `<FileTimestamp>` of a `PlayerActionFile`, written only for a measured file (`ShouldSerializeTruePeak`). An older
  playlist without it loads as "not measured"; an older player ignores the element (`XmlSerializer` skips unknown
  elements).

### As built

- `TruePeakMeter` (AudioChannelLibrary, `Sample providers`): `Measure(source, token)`, streaming (4096-frame chunks,
  per-channel sliding buffer, nothing held of the whole file). `TruePeakCache` (same folder): `Default`, `Request(file,
  last write time)` (one `BackgroundWorkerPool` thread, BelowNormal), `Measure` (now), `TryGetPeak` (no disk). Files are
  read by the new `IInputStreamProvider.CreateFileStream` (`FileCache`: the bytes into a `MemoryStream`, the same reader
  and PCM conversion as the cache's streams). `PlayerActionFile.AfterLoad` requests every reachable file; a valid saved
  `PlayerActionFile.TruePeak` goes in first (`TruePeakCache.Store`), so the request finds it and measures nothing.
  `TakeTruePeak` sets `TruePeak` (saved: `IsSaveNeeded`) and the ceiling. `FileUtility.RelPathToAbsolute` reads the
  time of an absolute path also without a root, so an added, dropped or replaced file saves its real `FileTimestamp`
  (it used to save `Date.MinValue` and be measured again at every load).
- Tool tip: `PlayerActionFile.ResampledVolumeCeiling As Single?` (XmlIgnore, IgnoreForReport; Nothing = not measured
  or not below 1; `DeviceInput.GetResampledCeiling(peak)`, whatever the setting). `AfterLoad` asks the cache with a
  callback (`TruePeakCache.Request(file, time, ended)`: called on the measuring thread when that measurement ended,
  also unreadable; not when the peak is known, then the action reads it at once); the action posts it to the
  `SynchronizationContext` of the load, as the format probe does. `FileFormatTextStyle` (`Skins/PlayerActionControl.xaml`)
  shows the second line through `StringFormatConverter` and a `{x:Null}` trigger.
- `DeviceInput(format, name, reader, isReporting, truePeak)` -> `VolumeCeiling` (`GetVolumeCeiling`: resampled, setting
  on, peak known; `1 / (peak x ResampledPeakMargin)`, margin 1.0116 = 0.1 dB); each `LinkWriter` gets it and
  `LimitVolume` scales its coefficients by ceiling / `AudioPlaybackInfo.Volume` (`ChannelModifierCollection.Scale`).
  `NAudioPlayer.AddInput` takes the peak from `TruePeakCache.Default` (files only, not the voice feedback) and logs it
  (`LogVolumeCeiling`).
- Setting: `KeepResampledBelowClipping` (user setting, default True; `AppConfiguration` dependency property ->
  `OutputDeviceHosts.KeepResampledBelowClipping`), check box "Keep resampled files below clipping" on the Audio output
  tab below "Resampling quality". The `.tpl` gets `<TruePeak>` (above).
- Measured silently (`C:\Temp\next-player\output-mixer\round27`: `peak\` cost of the estimates, `clip\Ceiling.cs` the
  user's files through the real `DeviceInput` / `LinkWriter` / `DeviceMixer`, two outputs as in "НГ 2019", volume
  1.00003; `clip\ceiling.txt`):

| File | True peak (8x) | Ceiling | Measuring (Debug build) | 48 kHz High, off -> on | 48 kHz Fast, off -> on | 44.1 kHz |
| --- | --- | --- | --- | --- | --- | --- |
| let it snow - plus (35 s) | 1.0992 (+0.82 dBTP) | 89.9 % | 0.5 s | 119 / 216 -> 0 / 0 | 118 / 218 -> 0 / 0 | 0 / 0, no ceiling |
| mack plus, "Синие" (51 s) | 1.1561 (+1.26 dBTP) | 85.5 % | 0.9 s | 488 / 683 -> 0 / 0 | 455 / 617 -> 0 / 0 | 0 / 0, no ceiling |
| 5 min plus (206 s) | 1.0784 (+0.66 dBTP) | 91.7 % | 2.8 s | - | - | - |
| Вальс (12 min) | 0.5849 (-4.66 dBTP) | none (169 %) | 5.3 s | - | - | - |

  (samples above 1.0 per output; "on" from 0, 1.23, 7.78 and 13.0 s: 0 every time, largest sample 0.89 to 0.99.)
  The resampler's own peak from 0 was lower (the user's 88 % for "Синие" = 1 / 1.136): the ceiling is set for any
  start position, so it is 0.25 dB lower than that start alone needs.
- Tests (category "Output mixer"): `TruePeakTest` (meter: a quarter-rate sine with full-scale samples measures sqrt(2),
  low sine, silence, stereo, three frames, cancel; cache: measure, background request, other / same timestamp,
  unreadable file, the `ended` callback: measured, unreadable, known, two requests), `AudioFileFormatTest` (the
  editor's ceiling: loud file measured before the load, quiet file, measured after the load = posted, notified and
  marks the action for saving; unreadable file), `SavedTruePeakTest` (the saved peak: XML round trip with and without
  it, an older file without it, an unknown element ignored, a valid saved peak not measured and its ceiling at once, a
  changed / missing / replaced file measured again, a saved playlist writes the element only for measured files, a
  loaded one is not modified), `UnreachableFileTest` (an absolute path without a root gets its time),
  `VolumeCeilingTest` (ceiling resampled / not / setting off / peak unknown; the quarter-rate sine resampled to 48 kHz
  at volume 1: 0 samples above 1.0 with the setting on, some with it off, High and Fast; volume
  below the ceiling and not resampled: the same samples as with the setting off; above it: the same as volume =
  ceiling; an effect raising the volume above it: no clipped sample), two in `NAudioPlayerOutputTest` (a measured
  file on a 48 kHz host gets a ceiling, an unmeasured one none), the setting's default in `AudioSettingsTest`. The
  allocation test of the mixer is unchanged and passes.

## Plan

1. ASIO through the host; other types as today. Host, registry, mixer, `DeviceInput` wrapping today's
   `VolumeProvider`s (one per link, each with its reader; the input reads them in one go and latches pause and seek
   for all); sinc resampler; test tone and voice feedback on ASIO through the host; mixer meters and clipping
   warning; the ASIO control panel button disabled while the host is open; `DriverResetRequest` closes the host;
   ASIO `Channels` follows the chosen driver. Tests: mixer sums and routing sample-exact, two channels of one input
   non-zero from the same frame for read sizes 64..4410, per-channel delays exact to the frame (impulse), an input
   added between reads starts on all its channels in the next read, removal after the fade without a step, clip
   count and clamp, meters per device channel; resampler gain within 0.1 dB to 18 kHz and no drift in frame count;
   `NAudioPlayer` on a hosted test interface whose player the test pulls: one `Init` for two links and two files,
   host closed after the show ends, pause / resume / stop / seek, device error ends the files; the existing audio
   suites green. Manual: ASIO4ALL, two outputs on its two channels, a stereo item and the smoke's tones; the
   `ITestDataWriter` recording of the mix proves the zero offset (ASIO4ALL bypasses the Windows engine, so loopback
   sees nothing).
2. Wave Out, DirectSound, WASAPI through hosts: endpoint formats, extensible formats, latencies, `Channels` of
   WASAPI and DirectSound from the endpoint, keep-awake as host holding, `OutputKeepAwake` removed. Tests: format
   selection, holding rules; smoke suite; loopback capture of two channels with different link delays (offset equals
   the delay difference, exact to the sample).
3. One reader per file per device: done (see "Stages 3 and 4 as built").
4. Remove the fallback switch and the per-link path: done in stage 2 (decision 8); `VolumeProvider`'s stand-alone mode
   removed with stage 3 (the test helper `TestLinkProvider` keeps its suite).

Risks for a live show: all files of a device are read on one device thread (ASIO: about 10 ms per buffer, with
decoding and resampling inside); a garbage collection suspends that thread (stage 3, and the GC latency mode during
the show); a host failure silences every output of that device at once; the first start of a show waits for the
device open (ASIO4ALL about 0.4 s to load the driver); ASIO devices are taken from other programs while the show
runs (decided).

## Decisions

- All output types, not ASIO only (the user, 2026-12-29).
- While the playlist is stopped (reset, nothing playing, paused or pending) the devices are released, ASIO included,
  so other programs can use them. The stream is open while the show runs.
- Clipping: a warning, no limiter.
- No note in the output editor about outputs of one card that Windows presents as separate devices (synchronous
  only inside one device).
- The user, 2026-12-29, on the open questions of stage 1:
  1. Hosts open at the show start, all devices of the environment in the background; a sound started while those
     opens are pending waits for all of them, at most a user setting for the devices other than its own (default
     1.5 s, which covers the 1.2 s first ASIO4ALL open; 0 = only its own; its own keeps 10 s); a device that failed
     does not hold it.
  2. "Show runs" = from the first start until the reset (as built).
  3. "Keep the outputs awake" becomes "keep shared devices open between shows": never ASIO, off by default, the saved
     setting's name kept; an idle host is the silent stream (`OutputKeepAwake` removed).
  4. ASIO rate: the driver's current rate.
  5. Both resampler qualities, 64 and 16 taps, by a user setting (default 64), and an indication when resampling runs:
     a message-list line per device and show, and "in use now" beside the setting.
  6. Shared-host latency: Wave Out 100 ms in 3 buffers with a new saved `Latency` (format addition approved), WASAPI
     and DirectSound 50 ms for new outputs, saved values kept.
  7. The channel count of WASAPI and DirectSound devices from Windows, devices above two channels opened with a
     speaker mask; speaker names in the editor later.
  8. No fallback switch: "One stream per sound" removed, and the per-link device path with it.
  9. The ASIO control panel button stays enabled while the player holds the driver: it opens the panel of the running
     driver; a rate changed there reopens the device at the new rate.
  10. The clip indication of the level bar shows only while clipping happens (with a short hold), not until the reset;
      the message-list line stays once per output and show, and names what was playing.
  11. Speaker names beside the channel numbers in the output editor: later, not now.
- The user, 2026-12-31: the Wave Out buffer as a drop-down (per computer), 100 ms in 3 buffers or 200 ms in 2,
  default 200 ms (section "Wave Out buffer setting"); the saved per-output `Latency` is no longer used.
- The user, 2026-12-31: "Clipping: do the setting, not option D" - a per-computer setting keeps a resampled file at
  or below its own no-clip volume (section above); no marker on the volume bar, "Set max volume" unchanged.
- The user, 2026-12-29 evening: the first-sound wait is a user setting (a maximum); the main window shows which
  outputs clipped during the show (Wendy; data `ClippedOutputs`); the sample rates of the devices and the files are
  shown (Wendy; data `DeviceSampleRate`, `FileSampleRate`, `FileChannelCount`).

## Open questions

- Keep resampled files below clipping (above): whether to measure only while the setting is on (today always, so
  switching it on applies at once, and the editor's tool tip shows the held volume either way).
