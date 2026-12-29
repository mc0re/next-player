Status: 2026-12-29 OPEN, not started. Next: Claus describes how each output type opens its device today (per file,
per link, per output) and proposes the design; the user decides the open questions; then build, ASIO first
(ASIO4ALL is installed on the development machine for testing).

# One stream per output device, with a mixer in front

## Goal

Every output device is opened once. Everything that plays on it - every file, every channel of the device the
environment uses - goes through a mixer into that one multi-channel stream, for all output types (Wave Out,
DirectSound, WASAPI, ASIO). Then:

- the channels of one device are synchronous sample for sample, which the delays and the 3D positioning rely on;
- an ASIO driver that allows one opening per program works with several outputs and several files at once;
- a sound starts without opening a device (no start latency of the device, no cut beginning).

## Known

- Today a playing file opens its own device stream per output it reaches (to be confirmed per output type by
  Claus; Rene's review: one `AsioOut` per link on the same driver, and the code's own remark says a driver serves
  one user). Stereo on one ASIO output worked for the user; several outputs on one driver are untested.
- Streams opened separately start close together, not together: the per-output delays and the automatic delays of
  the distance model (whole samples at rest, `ChannelModifierCollection.ToWholeFrames`) are exact only inside one
  stream.
- NAudio offers the parts: a mixing sample provider, a multiplexing provider (inputs to chosen device channels),
  and `AsioOut` with a channel offset and a multi-channel source.
- Related existing pieces that this replaces or absorbs: the output warm-up (`OutputWarmUp`), the "Keep the outputs
  awake between sounds" setting (`OutputKeepAwake`: a silent stream held on the used shared outputs), the level
  meters reading before the device (`OutputLevelMeter`).
- Synchronism holds inside one device. Two devices (two sound cards, a card and a USB headset) keep clocks of
  their own and drift against each other; no mixer changes that.
- Mixing costs little: a sum per sample. The latency is one device buffer, as today.

## Decisions

- All output types, not ASIO only (the user, 2026-12-29).
- While the playlist is stopped (reset, nothing playing, paused or pending) the devices are released, ASIO included,
  so other programs can use them. The stream is open while the show runs.
- Clipping: a warning, no limiter.
- No note in the output editor about outputs of one card that Windows presents as separate devices (synchronous
  only inside one device).

## Open questions

- When exactly the stream opens: at the first start (then the first sound waits for the device, as today, unless the
  warm-up opens it) or when the playlist is loaded and armed; and how the "keep the outputs awake" setting fits (it
  holds shared outputs between sounds; it must not hold ASIO while stopped).
- The stream's format: the device's own rate and channel count; files of another rate are resampled into the mix
  (today each file's stream is converted by the device layer). Which resampler, and is its quality good enough?
- Devices with more channels than Wave Out or DirectSound expose: is WASAPI (or ASIO) then required, and how is that
  shown in the output editor?
- What happens to the stream when a device is unplugged, the environment is switched or an output is edited while
  sound plays.
- Clipping: several files summed on one channel can exceed full scale, where today each stream is limited by
  itself (the device or Windows mixes). A limiter, or only the level bar's warning?
- Test tones, the level meters and the log of output levels: taken from the mix (then they show what the device
  gets, per channel).
- How it is verified: unit tests on the mixer (sample-exact sums, channel routing, delays across channels of one
  device); a loopback capture of two channels showing zero offset; ASIO4ALL for the single-opening case.
