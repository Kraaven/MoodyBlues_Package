---
title: Known gaps
description: What a recording does not capture yet.
---

- **Reconnects.** These work across short network drops, within the 15 s backoff. If the client
  gives up, the rest of that recording is lost; a new `StartRecording` starts a fresh one.
- **Spawned children reparented out of a clone** whose root is then destroyed are missing from
  the snapshot of a later recording, because the receiver could only create them through the
  root.
- **Snapshot size.** The snapshot is buffered before the socket opens. The 1 MB buffer holds
  roughly 55,000 changed objects; beyond that the oldest events are dropped (and counted in
  `DroppedEvents`).
- **Hooked assemblies only.** The post-processor rewrites only assemblies that reference
  MoodyBlues (or Assembly-CSharp). Object calls made by Unity packages or plugins are not hooked
  and are not recorded.
- **Objects made from nothing.** `new GameObject` and `GameObject.CreatePrimitive` are recorded as
  empty objects: they move and carry children, but their components and meshes are not part of the
  scene export, so a primitive is invisible in the replay. `InstantiateGameObjects` and clones of
  ordinary scene objects (not library prefabs) are not recorded; the Runtime Profiler lists them.
  A scene without a `MoodyBluesRuntimeManager` has no empty template, so none of this applies.
- **Every created object uses an ObjectID.** A run has 65,535 IDs, and an ID is never reused, even
  after the object is destroyed. Pool objects that are created and destroyed continuously.
- **Untracked parents.** Spawning or reparenting a tracked object under an object the recorder
  does not know (made by an unhooked assembly, an unrecorded prefab clone) registers that parent,
  and its untracked ancestors, as empty objects first, so the replay keeps the real hierarchy
  and the object follows its parent. Only an `EditorOnly` parent, or running out of IDs, puts it at
  the scene root.
- **Replaced Transforms.** An object made with `new GameObject` survives getting a RectTransform
  (adding a UI component). Scene objects and prefab clones do not: the replay deletes them and
  everything under them.
- **Refused destroys.** `Destroy` is recorded just before Unity runs it, so a destroy Unity then
  refuses still shows as deleted in the replay.
- **`TransformHandle` parenting** is not recorded.
- **Optimized rigs.** Models imported with *Optimize Game Objects* have no bone Transforms, so
  they replay in bind pose. Other skinned meshes are recorded through their bones, which are
  ordinary tracked Transforms (every bone at 40 Hz; only moving bones cost bytes).
- **The record key is in every build.** Anyone with a build can extract it and start junk
  recordings in the project (bounded by the project's session quotas). It cannot read anything or
  upload scenes. Rotate it from the dashboard if that happens.
