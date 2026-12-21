---
title: Code layout
description: Where things are in the package source, for contributors.
---

```
(repository root)                         the package (package.json, README.md, CHANGELOG.md, LICENSE (MIT))
  Runtime/                                assembly MoodyBlues (MoodyBlues.asmdef)
  Runtime/Config/MoodyBluesClientConfig.cs        optional per-scene config: mode, message size, export settings, ranges
  Runtime/Config/MoodyBluesProjectSettings.cs     the record key as Player builds carry it (generated asset), the key parser and URL checks
  Runtime/Config/MoodyBluesEnvFile.cs     reads and writes the keys in the .env file (Editor only)
  Runtime/Handshake/
    MoodyBluesHttpClient.cs               the handshake call (record key), retries, error messages
    HandshakeContracts.cs                 request and response DTOs
    SceneHasher.cs, SceneContentHash.cs   the scene hash (structural, content) and SHA-256 helpers
    SceneIdentity.cs                      scene GUID, the baked identity holder in Player builds
  Runtime/Recording/
    MoodyBluesSessionManager.cs           scene walk and hash (order -32000), 40 Hz capture, tracked set, subtree registration
    MoodyBluesSessionManager.Recording.cs recording API, load state, start snapshot
    MoodyBluesSessionManager.Spawns.cs    virtual prefab templates, spawn bookkeeping
    MoodyBluesTickDriver.cs               hidden component (order 1000): capture tick, auto start
    SceneWalk.cs                          the one ObjectID walk (real or virtual prefab library), shared with the editor export
    PrefabTemplate.cs                     a library prefab's template ID and structure
    MoodyBluesPrefabLibrary.cs            the per-scene prefab library asset (Collected, Always include)
    MoodyBluesObjects*.cs                 the public hooks the post-processor rewrites calls into (Instantiate, Destroy, SetActive, SetParent, ...)
    ObjectEvents.cs                       turns hooked operations into spawn, delete, show, hide and reparent events
    MoodyBluesObjectHookAttributes.cs     [MoodyBluesIgnoreObjectHooks], [MoodyBluesIncludeObjectHooks]
    MoodyBluesAudit.cs                    Editor-only audit trail the Runtime Profiler listens to
    MoodyBluesLog.cs                      developer log API (LogLevel, LogColor)
    MoodyBluesRuntimeManager.cs           the scene's prefab library, UnityEvent methods (Show / Hide / Delete / Spawn / SpawnByName)
    MoodyBluesMaintenanceSystem.cs        connect, KeepAlive, reconnect, EndSession
    TransformDiffJob.cs, TransformTracking.cs   Burst diff job and tracked-state structs
  Runtime/Wire/
    Serializer.cs, SerializerDecode.cs    33 event types; the decode that keeps sender baselines equal to the receiver's
    TransformEventDispatcher.cs           event selection and "did it change" checks
    RingBufferAccumulator.cs              the ring buffer and its skip marker
    EventSendBuffer.cs                    the streamer's outgoing buffer: event sizes, the in-flight send, drop / refuse on overflow
    MoodyBluesStreamer.cs                 the WebSocket, the send pump, log splitting
  CodeGen/                                assembly Unity.MoodyBlues.CodeGen: the IL post-processor that rewrites object calls into hooks
  Editor/                                 assembly MoodyBlues.EditorTools (UnityGLTF lives only here, never in builds; compiled only with UnityGLTF 2.25.1 or newer)
    PrefabLibrary/                        Collect Prefabs: collector, library service, automatic triggers, Inspectors
    RuntimeProfiler/                      the Runtime Profiler: auditor, log, window
    MoodyBluesObjectHooksSetting.cs       the Object recording switch (MOODYBLUES_NO_OBJECT_HOOKS)
    SceneExport/
      SceneGltfExporter.cs                UnityGLTF export; writes node extras (objectId, isHidden, invertLook, camera, lighting)
      ObjectIdExportPlugin.cs             the UnityGLTF hook that calls it
      SceneLookExporter.cs                MOODYBLUES_scene extension (ambient, fog, sky, sun, lightmaps) and lighting node extras
      SceneLookMath.cs                    lightmap UV conversion, RGBM encode/decode, ambient cube
      LightmapDecoder.cs                  decodes Unity lightmaps (HDR / RGBM / dLDR) to RGBM textures
      PostExporter.cs                     URP volume tone mapping, exposure, bloom (MOODYBLUES_URP only)
      MoodyBluesSceneExtension.cs         the extension's UnityGLTF carrier
      Resources/MoodyBluesLightmapDecode.shader   the decode blit shader
    MoodyBluesUploadKey.cs                the upload key: env var, else the .env file
    MoodyBluesSceneSetup.cs               MoodyBlues > Set Up This Scene
    MoodyBluesUploadClient.cs             scene check, gzipped scene upload, connection test (upload / either key)
    SceneIdentityBuildProcessor.cs        bakes the scene GUID and content hash into Player builds
    SceneContentHashEditor.cs             content hash; registered for Play mode
    MoodyBluesSceneExport.cs              editor export, saved exports, upload
    MoodyBluesBuildExport.cs              pre-build: export, upload
    MoodyBluesMenu.cs                     the MoodyBlues menu
    MoodyBluesSettingsProvider.cs         Project Settings > MoodyBlues entry, and Test Connection (dialog)
  Editor/Settings/                        the settings page: Page (UI Toolkit), Text + State (wording, tested), KeyTester (session cache), GitCheck, MoodyBluesSettings.uss
    MoodyBluesClientConfigEditor.cs       config inspector
  Editor/Core/                            assembly MoodyBlues.EditorCore (no UnityGLTF needed): MoodyBluesBuildKey, the record key in Player builds
  Editor/Installer/                       assembly MoodyBlues.Installer, present only while UnityGLTF is missing: asks once per Editor session, then adds it by git URL
Documentation~/                         this site (Astro Starlight); Unity ignores the folder
```

## The settings page

The page is a UI Toolkit page (`Editor/Settings/`): a status line (the first problem wins: no keys, record key
missing, a key rejected, server not reachable, keys of different projects or servers, upload key missing, no recorder in the scene,
scene not uploaded, otherwise *Ready to record*), the keys with where they are saved (and whether git ignores that file), the
active scene (set up, upload state from `POST /scenes/check` with the same scene ID and hash an export would have, *Check*
when it has not been asked, *Upload scene*), and two foldouts: *Recording options* and *All scenes and tools*. The wording is
decided by `MoodyBluesSettingsText` from a plain `SettingsState`, which the EditMode tests cover.
