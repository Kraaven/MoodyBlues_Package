---
title: Recording objects
description: What is recorded automatically, how to record the rest, and the prefab library.
---

Transform changes are polled and need nothing from the game. Everything that changes the
hierarchy (spawning, destroying, switching objects on and off, changing parent) is reported to the
recorder by **object hooks**, so game code uses plain `Instantiate`, `Destroy`, `SetActive` and
`SetParent`.

## Object hooks

At compile time an IL post-processor (`CodeGen`, assembly
`Unity.MoodyBlues.CodeGen`) rewrites calls to Unity's object lifetime API in your assemblies into
calls to `MoodyBluesObjects`. Each hook runs the real Unity call exactly once, keeps its result and
exceptions, and then tells the recorder. Outside Play mode, or without a recorder, a hook is the
Unity call and nothing more.

| Unity call | Hook reports |
|---|---|
| `Object.Instantiate` (13 overloads), `Object.InstantiateAsync` (17) | the clone with its original (`InstantiateObject`); async clones when the operation completes |
| `Object.Destroy`, `DestroyImmediate`, `DestroyObject` | the destroyed GameObject (`DeleteObject` for the topmost tracked objects; the backend deletes their subtrees) |
| `GameObject.SetActive`, `SetGameObjectsActive` | each object whose `activeSelf` really changed (`ShowObject` / `HideObject`, plus an absolute transform if it moved while hidden) |
| `Transform.SetParent` (2 overloads), `parent =`, `DetachChildren` | each transform whose parent really changed (`ReparentObject` with the new local transform) |
| `new GameObject` (3 overloads), `GameObject.CreatePrimitive` | a spawn of the library's built-in empty template: position, hierarchy and visibility are recorded, components and meshes are not (a primitive is invisible in the replay; the Runtime Profiler notes it). Needs a `MoodyBluesRuntimeManager` in the scene |
| `GameObject.InstantiateGameObjects` | nothing recorded; reported to the Runtime Profiler only ([Runtime Profiler](/MoodyBlues_Package/guides/runtime-profiler/)) |
| `TransformHandle.SetParent`, `parent =`, `DetachChildren` | nothing: the call is forwarded to Unity unchanged, so the parent change is neither recorded nor reported (the Runtime Profiler's parent poll can catch it) |

Method group conversions (`Action<bool> a = go.SetActive;`) are rewritten too.

**Spawns.** A spawn is recorded when the original is a prefab in the scene's prefab library
([prefab library](/MoodyBlues_Package/guides/recording-objects/#prefab-library)), or a live spawn that still has its prefab's shape. The clone's root and all its
children are tracked as consecutive IDs and the viewer builds the children from the template. If
something added or removed children while the clone was created, only its root is tracked and an
error is logged. A prefab that is not in the library is not recorded (an error in the profiler),
and neither is a clone of an ordinary scene object (a warning). A clone whose `Awake` spawns again
nests: the outer clone is registered first. A spawn made while nothing is recording is still
registered and reaches the next recording through its snapshot.

**Destroys.** Only a target that is a scene GameObject counts: destroying a component, a Transform
(Unity refuses), an asset or null reports nothing. `Destroy(go)` is recorded just before Unity runs
it, so a destroy Unity then refuses still shows as deleted. `Destroy(go, t)` with `t > 0` is
recorded when the object actually dies, at the capture tick that notices it.

**What is not rewritten:**

- The runtime (`MoodyBlues`), `MoodyBlues.EditorTools` and any `*.CodeGen` assembly.
- Editor-only assemblies (editor folders, asmdefs limited to the Editor platform).
- Test assemblies, unless they add `[assembly: MoodyBluesIncludeObjectHooks]`.
- Assemblies that do not reference `MoodyBlues` (Assembly-CSharp references it automatically), which
  includes Unity packages and plugins.
- Anything marked `[MoodyBluesIgnoreObjectHooks]` (assembly, class, struct, method, property, with
  the lambdas, local functions and iterators inside it), and Burst-compiled code.
- Everything, when the scripting define `MOODYBLUES_NO_OBJECT_HOOKS` is set (below).

A call to an overload that has no hook (for example one added by a Unity upgrade) is left alone and
the build prints a warning `MoodyBlues object hooks: no MoodyBlues hook for ...` with the file and
line. The post-processor never fails a compile.

**Switching it off.** *Project Settings > MoodyBlues > Recording options > Record object calls
automatically* is on by default. Turning it off sets `MOODYBLUES_NO_OBJECT_HOOKS` on every build
target and recompiles; nothing is rewritten then, and only the calls in [calling the recorder directly](/MoodyBlues_Package/guides/recording-objects/#calling-the-recorder-directly-and-from-unityevents) are recorded.

## Calling the recorder directly, and from UnityEvents

`MoodyBluesObjects` is public and has a method for every hook, with Unity's own parameters (for an
instance member, the instance comes first: `MoodyBluesObjects.SetActive(go, true)`,
`MoodyBluesObjects.SetParent(transform, parent)`). Code the post-processor skips can call it
directly: `MoodyBluesObjects.Instantiate(...)`, `Destroy(...)`, `DestroyImmediate(...)`,
`InstantiateAsync(...)` and the rest.

An Inspector UnityEvent that targets `GameObject.SetActive` or `Object.Destroy` is not a call in
code, so nothing rewrites it and the change goes unrecorded. Point the event at these
`MoodyBluesRuntimeManager.Instance` methods instead; each does the real Unity call and reports it:

| Method | Does |
|---|---|
| `Show(GameObject)` / `Hide(GameObject)` | Activates / deactivates the object. |
| `Delete(GameObject)` | Destroys the object and everything under it. |
| `Spawn(GameObject prefab)` | Spawns a library prefab where the prefab itself sits. |
| `SpawnByName(string, Vector3, Quaternion, Transform parent = null)` | Spawns a library prefab by name and returns it, or null if no library prefab has that name. Not callable from an Inspector event (several arguments). Prefer it to a list index. |

## Prefab library

The prefabs a scene can spawn are listed in a `MoodyBluesPrefabLibrary` asset, one per scene, in
`Assets/MoodyBlues/PrefabLibraries/`, referenced by the scene's `MoodyBluesRuntimeManager`. It has
two lists:

- **Collected**, read-only in the Inspector, filled by *Collect Prefabs*.
- **Always include**, editable, for prefabs nothing references directly (loaded by name or from a
  bundle). Entries here are left out of Collected.

Each prefab in the library gets template ObjectIDs, so adding or removing one renumbers the
objects after it, like any other scene edit: the scene then has a new version and needs export.

**What Collect Prefabs finds.** Prefab assets that a component in the scene refers to through a
serialized field: `GameObject` or `Component` typed, in arrays, nested serializable classes,
`[SerializeReference]` objects and UnityEvent arguments. It follows those references into the found
prefabs' own components and into referenced ScriptableObjects, so a spawner that picks from a
ScriptableObject list is found too. A reference to a prefab's child or component yields the prefab's
root, and a referenced model asset (`.fbx`) counts as a prefab. It does not find a prefab that is
only placed in the scene, prefabs in an `Editor` folder or whose root is tagged `EditorOnly`,
anything referenced only from an `EditorOnly` object, or the library and MoodyBlues config assets
themselves. The result is ordered by asset GUID, so the same project always gives the same list.

**When it runs.**

| Trigger | Notes |
|---|---|
| The *Collect Prefabs* button on the `MoodyBluesRuntimeManager` or library Inspector, or *MoodyBlues > Collect Prefabs* | Creates a library asset and links it if the scene has none (Undo-able; marks the scene dirty, does not save it: save the scene to keep the link). Not available in Play mode. |
| Entering Play | Automatic. |
| Saving a scene | Automatic. |
| Before a build | Automatic, for every recorder scene in the build; unopened scenes are read in a preview scene. Runs before the scene export, so the export includes the result. |

Automatic runs only update a library that is already linked. They never create one, never edit or
save a scene, and only write the asset when its list changed. A scene without a library gets one
warning that names the fix. A failure only warns, so Play and builds are never blocked. Two scenes
that share one library asset get a warning, because each would collect into the other's list.
