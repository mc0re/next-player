Status: 2027-01-02, steps A to E done: no disk or network work for the waveforms on the UI thread, commands back 4.1 s
after the start of a load of 72 rows (was 13.7 s); smoke scenario S31 measures and judges the three moments. Next:
the 3.2 s of row creation (accepted). The true peak pass of a fresh list runs on 2 to 3 workers and saves once at its
end (29 s instead of 88 s for 40 files in S31).

# Load time of a playlist

## Goal

A show playlist of 70 rows (58 audio files, 7 on a NAS share) left the window unresponsive for about 30 s after
"Loaded playlist". Three moments of a load are measured and logged, and the first two are short:

1. the UI responds (the rows are shown),
2. the playlist can be used (the commands are enabled again),
3. the waveforms and the rest of the background work (durations, true peaks, format probes) are done.

No `.tpl` or settings format change; the behaviour during a show is unchanged.

## Known

- The waveform of each row is asked by `WaveformConverter` (a `MultiBinding` of `PlayPositionWaveformStyle`,
  `Skins/PlayPositionControl.xaml`) through `WaveformStorage.GetGeometry` on the UI thread, once per row and per width
  change; a list of 72 rows asks about 150 times before the commands come back, about 220 times in all.
- The list is not virtualized: every row is created and laid out at a load. With the waveforms out of the way a row
  costs about 45 ms on the UI thread (a one-row playlist is shown after 0.65 s, 72 rows after 3.8 s).
- `FileCache` (`NextPlayer/Audio`) keeps the bytes of every file played or measured in memory: a file can be played
  when its place is gone later (by design). The waveform pass reads through it (`CreateStream`), so after a load every
  file is in memory; `TruePeakCache` reads without it (`CreateFileStream`).
- `FileTimestampCheck` asks a network path on a pool task, at most 5 s, and remembers an unreachable root until the
  next load (`Forget()` in `PlayerActionCollection`).

## As built

- Measurement (`NextPlayer/Diagnostics/PlaylistLoadTiming.vb`, started by `PlayerWindow.LoadPlaylist`): Information
  lines `Playlist load: <moment> after <N> ms; <R> waveform requests took <T> ms on the UI thread, <C> waveforms
  computed.` with the moments `rows shown` (first Input-priority turn after the load), `commands enabled`,
  `UI idle` (ApplicationIdle), `waveforms done` (`WaveformStorage.PendingCount` = 0), `background work done`
  (`BackgroundWork.PendingCount` = 0 over every `BackgroundWorkerPool` and the duration pass idle; polled every
  100 ms, given up after 10 minutes with `background work still running`).
- `WaveformStorage.GetGeometry` (UI thread) only looks up the figure cache by file name and width and queues the work;
  no disk or network access. The worker asks the file's last write time once per load (`FileTimes`, a `Lazy` per
  file; cleared by `ClearCache` at a load and by `Forget(file)` when a file is replaced). A file whose place does not
  answer has no waveform. A changed file gets a new waveform at the next load or replace (as before: a file changed
  on disk during a session is seen at the next load).
- Workers: `Min(4, Max(2, ProcessorCount \ 4))` threads, below normal priority. A job asked for a playlist or a file
  forgotten since (`GeometryStorage.Contains`) is skipped, and its result dropped, before the time is asked, after it
  and after the file is read.
- The samples are reduced while decoding (`WaveformSummary`): per block the sum and the count of the positive and of
  the negative samples (zero counts on both sides), at most 65536 blocks (16 bytes each, 1 MB a file), blocks merged
  in pairs when full. `GetPoints(width)` draws as the old per-sample code did, each block at the pixel of its middle
  sample. Up to 65536 samples the drawing is identical; above, a block that straddles two pixels moves the means by a
  few thousandths of full scale: rendered at 30 px height, only anti-aliased edge pixels differ (at most 48/255 grey,
  widths 300 to 1500; `WaveformSummaryTest` holds the largest deviation of a 3 000 000-sample signal at 0.005).
  `GetMaxSample` comes from the summary.
- A computed waveform refreshes only the rows of its file: `WaveformTargets` (weak references, per file) registered
  by `WaveformConverter.Convert`, `GeometryUpdated` raised at Background priority, the row's `TrackGeometry`
  `MultiBindingExpression.UpdateTarget()`. The `AppConfiguration.UpdatedCount` toggle, which re-ran every row's
  converter, is gone.
- The commands come back at Loaded priority (`PlayerWindow.EndPlaylistLoading`): after the layout and the rendering
  of the rows, before input and before the waveform results (Background). They no longer wait for the waveform pass.

## Measurements

Generated playlist, `.claude/tests/ui/load/make-load-playlist.ps1` (defaults): 40 mono 16-bit WAV files of 180 s,
606 MB, 32 local files twice and 8 through `\\localhost\c$`, 72 rows. "Load saved" has times, durations and true
peaks saved, "Load fresh" none. Copy player (`player.ps1 start <tpl> -Copy`), ms after "Loading playlist":

| Moment | saved, before | saved, after | fresh, before | fresh, after |
|---|---|---|---|---|
| rows shown | 13681 | 3970 | 13866 | 3837 |
| commands enabled | 13697 | 4066 | 14177 | 4051 |
| UI idle | 13712 | 6048 | 14195 | 5118 |
| waveforms done | 13785 | 6319 | 13974 | 5935 |
| background work done | 13785 | 6320 | 115710 | 5935 |
| waveform requests / UI time | 3139 / 7384 ms | 213 / 19 ms | 3139 / 6679 ms | 222 / 25 ms |
| peak working set | | 952 MB | 2.9 GB | 951 MB |

Single runs. The "fresh, after" column was measured on a "Load fresh.tpl" that the "before" run had already saved
with its true peaks, so it is a saved load. On a really fresh copy (smoke S31, 2027-01-02, two runs) rows shown 3.0 to
4.1 s, commands enabled 3.7 to 5.0 s, waveforms done 3.8 to 5.4 s, but background work done after 80.6 and 88.0 s: the true peaks are
measured one file at a time on one below-normal thread (`TruePeakCache`, about 2 s per 180 s file, the network
files as fast), and the playlist is saved after each (39 saves). The fresh "before" 115 s is the same pass, longer
under the old load. Since the pass runs on `TruePeakCache.GetWorkerCount` workers (Min(3, Max(2, processors \ 4)),
3 here with 16 processors) and the window saves once when it has ended (`TruePeakCache.MeasurementsEnded`;
`PlayerActionCollection.IsMeasuredPeak` keeps each result from scheduling the auto-save), S31 `load-time\round3`:
fresh rows shown 3.1 s, commands enabled 3.5 s, waveforms done 4.4 s, background work done 29.1 s with 3 saves (two
about 1 s after the load, for the durations measured and a relayed `PresentationFile` change, one at the pass's end,
before "background work done"), peak working set 1572 MB; saved 3.5 s, no save.

Smoke scenario S31 (`.claude/tests/ui/smoke-tests.md`, `load/load-time.ps1`) generates the list into
`C:\Temp\next-player\load-playlist`, loads "Load fresh.tpl" and "Load saved.tpl" in copy players and judges (1) at
most 10 s, (2) at most 12 s, (3) at most 240 s fresh / 20 s saved, the waveform requests at most 600 taking at most
250 ms on the UI thread.

## Decisions

- The waveform keeps reading through `FileCache`: after a load every file is in memory and plays when its place is
  gone (the design); the summary replaces only the kept sample lists.
- The commands are released at Loaded priority rather than after the waveform pass (the old Background post came
  after every waveform result already queued).
- No virtualization: dropped by the user (2027-01-02), the 3 s of row creation are accepted. It would need a `VirtualizingStackPanel` as the direct content of the playlist's
  `ScrollViewer` with `CanContentScroll="True"` (`ScrollUnit="Pixel"`), the add mark out of `PART_AddMarkHost`, and
  rework of what needs every row container: the drag and drop marks (`PlaylistControl.vb`, container lookups), the
  `SharedSizeGroup` `TimeGroup` column width (measured over realized rows only), the `KeyBinding`s on the
  `ItemsPresenter`, scrolling a row into view and the UI Automation scripts that read rows (`Get-PlaylistRowElements`).

## Open

- The 3.2 s of row creation for 72 rows (about 45 ms a row) on the UI thread: accepted; a lighter row template
  would be the way if it matters again. Not profiled.
- Each measurement reads its file whole into memory (`CreateFileStream`): with three workers up to three files at
  once (the fresh run's peak working set 1.6 GB against 0.95 GB saved). Reading from disk instead would cap it.
