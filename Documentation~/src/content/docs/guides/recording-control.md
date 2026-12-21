---
title: Recording control and logs
description: Start and stop recordings from code, name them, write logs, and change settings per scene.
---

**Recording control** (`MoodyBluesSessionManager.Instance`). In *Start Recording on Load* mode
none of this is needed. In *Custom Recording Control* mode, which Quest and mobile builds should
use:

| Call | Does | Callback |
|---|---|---|
| `StartRecording(onStarted)` | Starts a new backend session. | `true` once connected; `false` if the backend was not reached within 60 s, the start was cancelled, or a recording is already running |
| `StopRecording(onDone)` | Writes `EndSession`, sends the rest, closes. Never blocks. | `StopResult`: `Completed` (the server stored everything), `Incomplete`, `NotRecording` |
| `IsRecording` | True from `StartRecording` until the recording stops or fails to start. | |

**Recording metadata.** Optional, shown by the backend next to the recording. Set it before
`StartRecording`; values set after the handshake apply to the *next* recording.

| Call | Does |
|---|---|
| `SetLabel(string)` | Free-form label, max 100 characters |
| `AddTag(string)` / `ClearTags()` | Up to 20 tags of at most 40 characters (the server lowercases and dedupes) |

The client enforces these limits itself (truncates, drops extra tags, logs one warning), because the
server answers 400 and creates no session for over-limit values. `buildVersion`
(`Application.version`), `platform` and `unityVersion` are sent automatically.

On Quest, call `StopRecording` from `OnApplicationPause(true)`: the OS can kill a backgrounded app
without `OnApplicationQuit` running. In both modes a recording also ends when the component is
disabled or destroyed and on quit; those paths stop synchronously, blocking for at most 2 s.
`StopRecording` during a reconnect waits for the connection to come back (up to 10 s) so the
recording still ends cleanly. A lost connection is retried for 60 s (1, 2, 4, 8 s, then every
8 s); after a reconnect, or after events were dropped, the transforms and the session's spawns,
parents, deletes and visibility are sent again. A server close with 1008 or 1002 (limit, storage, pause, suspension) ends the recording
with one warning and no reconnect. On pause the tail is flushed (0.5 s at most); on resume the
connection is checked at once, and in Start Recording on Load mode a failed reconnect starts one
new recording. Scales below 0.25 are sent as absolute scales. See the [wire protocol](/MoodyBlues_Package/reference/wire-protocol/#85-recording-lifecycle-and-the-start-of-recording-snapshot), Sections 8.5 and 8.6.

**Logs** (`MoodyBluesLog`). These are the only events the replay viewer lists for the user:

```csharp
MoodyBluesLog.Info("Checkpoint reached");
MoodyBluesLog.Warning("Low health");                     // yellow by default
MoodyBluesLog.Error("Fell out of the world", LogColor.Violet);
```

Info defaults to gray, Warning to yellow, Error to red; the optional `LogColor` overrides it
(16 colours: Gray, White, Red, Orange, Yellow, Lime, Green, Teal, Cyan, Sky, Blue, Indigo, Violet,
Pink, Rose, Brown). Safe from any thread. Logs are dropped while nothing is recording; a log is
capped at 16 KB. `Debug.Log` output is not forwarded.

## Per-scene settings

They are optional. A scene that needs different settings gets a config asset
(Assets > Create > MoodyBlues > Scene Config, `MoodyBluesClientConfig`) in the `Config` field of
its `MoodyBluesSessionManager`. Without one the defaults are used. It holds:

- `recordingEnabled`, a master switch that makes everything inert
- `recordingMode`: *Start Recording on Load* or *Custom Recording Control* ([recording control](/MoodyBlues_Package/guides/recording-control/))
- `messageSize`: the largest WebSocket message, 8, 32 or 128 KB
- *Export Scene on Build* (default on, [scene export](/MoodyBlues_Package/guides/scene-export/)); turning it off shows a dialog: the scene then
  has to be exported by hand
- the tunable quantization ranges, hidden behind a "Quantization Ranges" foldout with a
  "Reset to defaults" button. They are sent as 16-bit floats, so they are rounded to about 3
  significant digits and capped at 65504.
