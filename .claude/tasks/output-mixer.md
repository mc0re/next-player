Status: 2026-12-29 OPEN, analysed and designed, nothing built. Next: the user answers the questions below; then stage 1
(ASIO through the shared device host) is built and tested; stages 2 and 3 follow.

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
3. One reader per file per device: `VolumeProvider` split into the input's source part (reader, history, fade,
   seek) and a writer per link; allocation-free audio path (ring buffer for `DelayedBuffer`, blends into
   preallocated modifiers). Tests: the `VolumeProvider` suites moved over, an allocation check
   (`AppDomain.MonitoringTotalAllocatedMemorySize`) over a long read with blends and delays.
4. Once proven: remove the fallback switch and the per-link path.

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

## Open questions (recommendation in brackets)

1. When a host opens: at the first start of the show, every device of the environment at once in the background,
   the first sound waiting only for its own device [yes]; or only when a sound needs it.
2. "Show runs" = from the first start to the reset (paused and pending triggers included), or while any sound, test
   tone or voice feedback plays [yes].
3. "Keep the outputs awake": becomes "keep shared devices open between shows" (never ASIO) [yes, off by default].
4. ASIO rate: the driver's current rate as set in its control panel [yes], or a rate chosen per ASIO output (saved).
5. Resampler for files of another rate: WDL sinc 64 taps [yes] or 16 taps (cheaper, -2.5 dB at 20 kHz).
6. Latency of the shared hosts (a new sound waits behind queued silence): Wave Out 100 ms in 3 buffers (a new saved
   `Latency` like WASAPI's), WASAPI and DirectSound default 50 ms for new outputs, saved values kept [yes].
7. More than two channels: read the channel count of WASAPI and DirectSound devices from Windows (today fixed at 2)
   and open such devices with a speaker mask [yes]; speaker names beside the channel numbers in the editor [later].
8. A fallback switch (application setting, "one stream per sound", off) while stages 1-3 settle [yes].
9. ASIO control panel button while the show runs: disabled [yes], or opened on the running driver.
10. Clipping warning: the level bar's peak turns red until the reset, and one message per output per show [yes].
