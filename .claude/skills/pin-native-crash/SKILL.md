---
name: pin-native-crash
description: Find the cause of a NexT Player crash that leaves no managed trace (an access violation in a native DLL such as MMDevAPI, nothing in the Serilog log) by proving which managed object died first. Use when `player.ps1 crashes` shows a native fault and the suspect is a COM callback, a native handle or a registration held by a managed object.
---

# Pin a native crash to a managed object's lifetime

A native component that calls back into a managed object keeps no reference to it. When the object becomes garbage
while still registered, the next callback runs into freed memory: a crash in the native DLL, no managed stack, no
log line. Idle runs survive (no callbacks), a busy moment kills (a playback start sends many notifications).

1. Reproduce with one smoke scenario and keep the evidence:
   `.claude/tests/ui/run-smoke.ps1 -Scenario 'S7' -Out C:\Temp\next-player\<task>\round<N>\before`, then
   `.claude/scripts/player.ps1 crashes` for the faulting module and offset. Do this two or three times: the rate
   tells later whether the fix worked.
2. Throw-away diagnostic build (never committed): in the suspect class
   - log `Environment.StackTrace` and an instance number in the constructor (who creates it, how many),
   - add a `Finalize` override that logs the instance number and the time,
   - write with `IO.File.AppendAllText` to a file under `C:\Temp\next-player\<task>\round<N>\`, not through
     Serilog (the process dies before it flushes).
3. Run the scenario again and compare the times: a finalizer line shortly before the crash event, for an instance
   that was still registered, is the proof. The constructor stacks show where the orphan comes from (a second
   instance made by `XmlSerializer` and replaced by a property setter was the case of
   `.claude/tasks/wasapi-crash.md`).
4. Remove the diagnostic code (`git checkout -- <file>`), then fix the lifetime: one long-lived owner holds the
   native registration and itself, unregisters on clean-up, and does no work on the native callback thread (queue
   to the thread pool, raise an event there).
5. Prove the fix with the same scenario at least six times in a row, no crash events, then the whole smoke suite.
   Report the before and after counts.
