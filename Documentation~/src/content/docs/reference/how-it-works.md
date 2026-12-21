---
title: How it works
description: Where the Unity client sits, how a recording runs, and the accuracy it guarantees.
---

The running game sends one thing, a compact binary event stream while recording: quantized transform
changes for every tracked object, lifecycle events (spawn, delete, show, hide, reparent), and
developer logs written with `MoodyBluesLog`. It never uploads the scene. The scene is exported as a GLB
and uploaded from the Unity Editor, with a second key that never ships in a build.

## Where it sits

```
 This client                                Backend                              Browser
 -----------                                -------                              -------
 Awake (first in the scene): walk scene, assign ObjectIDs, hash scene (no export needed)
 [Editor: build / MoodyBlues menu] export GLB ▶ POST /scenes/check, POST /scenes/{id} (upload key)
 StartRecording: POST /handshake ─────────▶ creates the session (record key)
                    ◀── webSocketUrl, streamToken, sceneMissing
 connect WebSocket, BeginSession ─────────▶ appends to the session's raw log
 snapshot of changes since Start ─────────▶       "
 40 Hz: transform deltas ─────────────────▶       "
 spawn/delete/hide/show/reparent, logs ───▶       "
 StopRecording: EndSession ───────────────▶ compiles curves, events, logs ─────▶ replay viewer
```

The client never talks to the browser. Everything the viewer shows comes from the GLB this client
exported plus the events it streamed, which the backend compiles into a replay file.

## The core idea: shared ObjectIDs

Geometry is sent once, out of band. The stream carries only small transform deltas keyed by a
16-bit **ObjectID**. Both sides agree on what each ID means because of three things:

- **Assignment.** In its `Awake`, which runs before every other script's ([how it works](/MoodyBlues_Package/reference/how-it-works/)),
  `MoodyBluesSessionManager` walks the scene depth-first (`SceneWalk`) and gives every Transform
  the next ID, starting at 1, static or not. Objects tagged `EditorOnly` are skipped, because
  Player builds strip them. The scene's prefab templates ([prefab library](/MoodyBlues_Package/guides/recording-objects/#prefab-library)) get IDs in the same walk, as
  the last children of the `MoodyBluesRuntimeManager`.
- **Export.** The GLB exporter writes that same ID into each node's `extras.objectId`. The backend
  and the viewer find nodes only by this ID, never by name or index. Editor exports use the same
  walk, so they produce the same IDs as the running game.
- **Detection.** The scene hash changes whenever the scene's content or layout does. It combines
  a content hash (Unity's dependency hashes of every asset the scene uses, scripts excluded) with
  a structural hash (hierarchy paths, IDs and local transforms of the scene as saved, sampled in
  that first `Awake`; UI objects, i.e. with a RectTransform or under one, are not hashed, since their layout depends on screen size, and UI edits are caught by the content hash). Neither needs an export, and the build bakes the content half into each scene. A new hash means a new revision is uploaded from the Editor, and old sessions keep replaying against
  the revision they were recorded in.

IDs are positional and never reused within a session. A recording belongs to one scene revision
by design ([wire protocol 5.1](/MoodyBlues_Package/reference/wire-protocol/#51-a-session-is-bound-to-one-scene-revision)).

## Components


Add to the scene:

| Component | Role |
|---|---|
| `MoodyBluesSessionManager` | Scene walk, capture loop, the tracked set, the recording API, handshake and connection. Runs at `[DefaultExecutionOrder(-32000)]`, so its `Awake` is the first in the scene: it walks the scene, captures its load state and hashes it before any other script runs. |
| `MoodyBluesRuntimeManager` | Holds the scene's prefab library (the prefabs the scene can spawn) and the methods an Inspector UnityEvent can call ([calling the recorder directly](/MoodyBlues_Package/guides/recording-objects/#calling-the-recorder-directly-and-from-unityevents), [prefab library](/MoodyBlues_Package/guides/recording-objects/#prefab-library)). A scene that spawns prefabs needs one. |

The session manager adds a hidden `MoodyBluesTickDriver` to its own GameObject. The driver runs at
`[DefaultExecutionOrder(1000)]`: its `LateUpdate` runs the capture tick after the game's scripts'
`LateUpdate`, and its `Start` runs the automatic start and any `StartRecording` calls made earlier.


## When the game runs

1. **Prefab templates.** The scene's prefab library ([prefab library](/MoodyBlues_Package/guides/recording-objects/#prefab-library)) is virtual in the running game:
   nothing is instantiated. The walk reserves ObjectIDs for each listed prefab's template and
   reads its structure from the prefab asset, as if the templates sat inactive under
   `RuntimeManager/PrefabInstanceLibrary`. These are what spawns are matched against, in the game
   and in the viewer.
2. **Scene walk** (`SessionManager.Awake`) assigns IDs, templates included.
3. **Load state** (same `Awake`). Before any other script's `Awake`, the client records every
   tracked object's pose, parent and active state, and computes the scene hash. A script that
   randomises positions or spawns and destroys objects in `Awake` or `Start` therefore does not
   change the hash or the IDs: those changes reach the recording through its snapshot (step 6).
   Nothing is exported or uploaded: the running game never does either.
4. **Recording start** (`StartRecording`, automatic in *Start Recording on Load*, run by the tick
   driver's `Start`, after every other script's `Start`). Sends
   `POST /handshake` with `{sceneId (scene asset GUID), sceneHash, sessionId}` and
   the `X-MoodyBlues-Ingest-Key` header (the record key), retrying network errors and 5xx
   answers with 1, 2, 4 and 8 s backoff. Answers that cannot change on a retry are final and
   logged with a fix: 401 (wrong or rotated key), 403 (recording paused for the project, or the
   wrong kind of key), 429 (recording quota reached: too many recordings at once or today) and
   507 (the project's storage is full). The handshake and the WebSocket connect together have
   60 s; past that the start fails. The response is `{ webSocketUrl, streamToken, sceneMissing }`.
5. **Missing scene.** If `sceneMissing` is true the server has no copy of this scene version.
   The client logs one warning per recording (upload it from the Editor: *MoodyBlues > Upload
   Pending Exports*, or build with the upload key set) and keeps recording; the recording
   replays once the scene arrives.
6. **Snapshot.** The first events of each recording describe every change since the scene loaded: deleted
   objects, live spawns, reparents, moved objects and visibility changes. That makes a recording
   started late, or a second recording in the same scene, replay correctly ([wire protocol 8.5](/MoodyBlues_Package/reference/wire-protocol/#85-recording-lifecycle-and-the-start-of-recording-snapshot)).
7. **Streaming** (`Wire/MoodyBluesStreamer`, `Recording/MoodyBluesMaintenanceSystem`).
   - **Connect.** The upgrade request carries the handshake's stream token in the
     `X-MoodyBlues-Stream-Token` header. `BeginSession` (19 bytes) goes first, carrying the
     protocol version, capture rate and every quantization range.
   - **Capture.** At 40 Hz in the tick driver's `LateUpdate`, after the game's own `LateUpdate` calls, a Burst job (`TransformDiffJob`, the only diff path)
     compares every tracked transform against the last value *sent* and the smallest event that
     covers the change is emitted.
   - **Lifecycle.** Lifecycle events and logs are written the moment they happen, each with its
     own timestamp.
   - **Buffering.** Events are serialized straight into a ring buffer (`EventSendBuffer`) and sent
     in whole-event messages of up to the configured message size. If the socket cannot keep up,
     the buffer drops its oldest unsent events; while a send is in flight it refuses new events
     instead, because the in-flight bytes cannot be touched. Both count in `DroppedEvents`, and
     the client re-sends absolute transforms for everything afterwards ([wire protocol 8.4](/MoodyBlues_Package/reference/wire-protocol/#84-backpressure)).
   - **Keepalive.** A `KeepAlive` goes out every 5 s of real time.
   - **Reconnect.** Backoff of 1, 2, 4 and 8 s, reusing the same URL and token. The backend
     appends to the same session.
   - **End.** `EndSession` reports the reason and four counters: promotions, rotation widenings,
     hard clamps and dropped events.

While nothing is recording, the capture tick only maintains the tracked set. Spawns, destroys,
activations and reparents are still registered, and reach the next recording through its
snapshot.


## Accuracy guarantees

- **No drift.** Each delta is encoded against the value the client last *transmitted*, decoded
  back out of its own bytes (`SerializerDecode.TryApplyTransformEvent`). The backend uses the same
  arithmetic, so error stays within one quantization step however long the session runs
  ([wire protocol 11](/MoodyBlues_Package/reference/wire-protocol/#11-precision-guarantee)).
- **Zero is exact, and a stopped object is silent (protocol v4).** Signed fields are quantized
  symmetrically (`(float)q * (R / (float)L)`, [wire protocol 9](/MoodyBlues_Package/reference/wire-protocol/#9-quantization-reference)), so a still component decodes to exactly 0.
  A property counts as changed only if its delta quantizes to a non-zero code ([wire protocol 9.1](/MoodyBlues_Package/reference/wire-protocol/#91-the-change-gate)), and a
  pure single-axis rotation is sent as the 2-byte single-axis event because it is the more
  accurate encoding ([wire protocol 6.5](/MoodyBlues_Package/reference/wire-protocol/#65-which-event-is-chosen)). The default per-tick rotation range is +/-0.25 per component
  (about 29 degrees per tick).
- **No silent clipping.** A delta that does not fit its range is promoted to an absolute event
  instead of being clamped. Only a value beyond the absolute range is clamped; that is counted in
  `HardClamps`, and the dashboard shows a warning.
- **Coordinate spaces.** The stream carries Unity local transforms (left-handed); the GLB is glTF
  (right-handed). The backend converts the same way UnityGLTF does: X position and the Y/Z
  rotation components are negated, and nodes flagged `invertLook` first get UnityGLTF's 180° turn
  about Y. That flag exists because UnityGLTF flips any GameObject with a Camera or Light
  component, and the receiver cannot reliably infer that from the GLB alone ([wire protocol 13.4](/MoodyBlues_Package/reference/wire-protocol/#134-coordinate-spaces)).
