Status: 2026-12-26 - requested, not started. Next: the level measurement in the library (Claus), then the scenarios (Vibeke) and the script (Steve).

# Smoke test on the real output

## Goal

The UI smoke test (`.claude/tests/ui/run-smoke.ps1`) must detect whether these work, by checking what really goes
to the outputs, not what the rows and the log say:

- main playback and parallel playback;
- a volume effect on a main action and on a parallel action;
- a panning effect on a main action and on a parallel action.

## Why

Unit tests and the smoke test passed while the user could not hear the panning effect of the example playlist and a
manual start ignored its marks (2026-12-26). The present scenarios read row states, positions and log lines; none
reads the signal.

## Approach (proposed, to be confirmed by Claus)

- The library measures the level (peak, per physical channel) at the last point before the device, after volume,
  panning, links and delays. The same value feeds the level meter the user asked for in the "Physical channel"
  editor, so one measurement serves both.
- The test reads the levels without the UI thread being in the way: a log line on request or a small automation
  value; decided when the measurement exists.
- A playlist of its own with generated tones (a different frequency or a one-sided file per action), so a level on
  the left or right output can be attributed: silence before the start, level while playing, the level following
  the volume effect's curve, the left/right ratio following the panning effect's curve, for main and for parallel.
- The computer volume stays 0: the measurement sits before the device, so no sound is needed.

## Open questions

- Is a loopback capture of the device wanted as well (proves the device really received the signal, but depends on
  the device and on the volume setting)?
- Tolerances of the level comparison on a loaded or locked machine.
