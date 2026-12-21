---
title: Runtime Profiler
description: Find what your game does that a recording cannot show.
---

*MoodyBlues > Runtime Profiler* opens an Editor-only window that audits Play sessions for what the
recording does not capture (`Editor/RuntimeProfiler/`, with the recorder's audit
hooks in `MoodyBluesAudit.cs`). It is on by default; the *Auditing* toggle in the window turns it
off, and then nothing is polled. It does not exist in builds: its assembly is Editor-only and the
recorder's audit calls are compiled out.

It runs once per rendered frame, after the capture tick, and compares the live scene with what the
recorder believes:

- **Hierarchy.** New objects the recorder does not know, tracked objects destroyed or reparented
  behind the hooks, and Transforms replaced by a RectTransform (adding a UI component does this:
  the replay then deletes the object and everything under it, except for objects made with
  `new GameObject`, which keep their ID).
- **Active state.** Each tracked object's `activeSelf` against the last state the hooks reported.
- **Movement.** Each tracked object's real pose against the recorder's baseline (the pose the
  receiver holds), out-of-range values, and untracked renderers that move.

It only reports and never repairs, because repairing would make an Editor recording look right
while builds are wrong. Findings are grouped into rows by category (Created, Destroyed, Replaced,
Parent, Active, Movement, Tracking, Setup) and severity (info, warning, error). For example, an
untracked object that renders is an error and one without a renderer a warning, an unhooked
parent or active change is an error while recording, a spawn of a prefab that is not in the
library is an error, a clone of an ordinary scene object is a warning, and an assembly that does
not reference MoodyBlues is an info row under Setup. Each row carries advice and can ping the
object. The toolbar filters by severity and category, and has *Clear*, *Clear on Play*, *Pause on
Error* and an export menu.

The baseline depends on when auditing starts. With the toggle on when Play starts, the baseline is
the recorder's scene walk, so everything scripts do in `Awake`, `OnEnable` and `Start` is audited.
Switched on in the middle of Play, the baseline is that moment and nothing earlier is reported.

Known miss: an unhooked create that is cancelled by an unhooked destroy under the same scene root
within one frame leaves that root's object count unchanged, so neither is seen.
