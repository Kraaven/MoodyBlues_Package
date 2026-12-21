---
title: Scene export and the menu
description: How scenes get to the server, what an export holds, and every MoodyBlues menu item.
---

The backend can only replay a recording once it has the GLB of the scene revision it was recorded
in. That GLB is made and uploaded by the Editor, never by the running game:

- **On build.** With *Export Scene on Build* on (the default), every Player build first exports
  each recorded scene in it and uploads the ones the backend lacks, using the upload key. A
  failed export or upload, or a missing upload key, only logs a
  warning; it never fails the build.
- **By hand.** *MoodyBlues > Export This Scene* / *Export All Scenes* export and upload;
  *Upload Pending Exports* retries saved exports.

The editor export opens the scene as saved, builds the prefab templates for real (the GLB needs
them; the running game reserves the same IDs without instantiating anything), exports, removes the
templates and reopens the scenes you had. The GLB is saved to
`Library/MoodyBlues/Exports/` until the backend confirms it has that revision. The scene hash is
computed in the Editor exactly as the running game computes it (content hash plus structural
hash), so the upload matches the handshake.

**What the GLB carries for the look of the scene.** Besides geometry and materials, the export holds
the scene's lighting so a viewer can reproduce the game's look ([wire protocol 13.3](/MoodyBlues_Package/reference/wire-protocol/#133-scene-export-gltf)): per node,
`static`, `lightmap` (lightmap index and a UV scale/offset already converted to
glTF UV space), `lightBake`, and `shadowCasting` / `receiveShadows` (only when not Unity's defaults); and a `MOODYBLUES_scene` root extension with the ambient light as a
six-face cube, fog, sky, the sun's ObjectID, the mixed lighting mode, URP post-processing
(tone mapping, exposure, bloom; only in URP projects) and every baked lightmap as an RGBM-encoded
lossless PNG. Lightmaps are decoded from whatever Unity stored on the current platform (BC6H, RGBM
or double-LDR), so the result does not depend on it. Directional lightmaps and shadowmasks are not
exported. The scene hash includes an export format version (`SceneHasher.ExportFormatVersion`), so
a client that exports more data creates new scene versions rather than reusing an older GLB.

**The MoodyBlues menu** (the same tools are buttons in *MoodyBlues > Settings*):

| Item | Does |
|---|---|
| Settings... | Opens Project Settings > MoodyBlues: the two keys, the active scene's state, the recording options and these tools as buttons. |
| Set Up This Scene | Adds a `MoodyBluesSessionManager` and a `MoodyBluesRuntimeManager` to the active scene if missing (on one object, as in the samples), with Undo, selects it, marks the scene dirty and collects the prefab library. Running it again changes nothing. |
| Install UnityGLTF | Only shown while UnityGLTF is missing: installs `org.khronos.unitygltf` from `https://github.com/KhronosGroup/UnityGLTF.git#release/2.25.1`. |
| Test Connection | Asks the server which project each key belongs to and what kind it is (`GET /connection` returns `{ projectName, keyKind }`), and shows both answers. |
| Export This Scene | Exports the active scene and uploads it with the upload key. |
| Export All Scenes | Every scene under `Assets/` with a `MoodyBluesSessionManager`. |
| Upload Pending Exports | Uploads saved exports the backend does not have yet (needs the upload key). |
| Collect Prefabs | Updates (or creates and links) the prefab library of every open scene with a recorder ([prefab library](/MoodyBlues_Package/guides/recording-objects/#prefab-library)). |
| Runtime Profiler | Opens the Editor-only profiler window ([Runtime Profiler](/MoodyBlues_Package/guides/runtime-profiler/)). |
| Validate Scenes | Lists a missing or invalid record key, a `MoodyBluesRuntimeManager` without a prefab library or with an empty, stale or shared one, models imported with *Optimize Game Objects* (their bones are not recorded), renderers whose material count differs from their submesh count (UnityGLTF then maps materials differently from Unity), and scenes with export switched off. |

**When the hash at runtime differs from the editor export.** The structural hash is sampled in the
session manager's `Awake`, before any other script's, so it describes the scene as saved, which is
what the Editor exports. Scripts that randomise positions or spawn and destroy objects in `Awake`
or `Start` do not change it, and their changes reach the recording through the snapshot. A script
with an even earlier execution order than the session manager (`-32000`) can still change the scene
before it is hashed; then the handshake reports `sceneMissing` and the replay waits. The hash
covers hierarchy paths, IDs and local transforms of non-UI objects, not active state. A path step is the name plus
the object's index among its *walked* siblings: `EditorOnly` objects, which a Player strips, are
not counted.
