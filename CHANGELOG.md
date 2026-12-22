# Changelog

## [Unreleased]

### Added

- Two samples, **The Rising Dungeon** and **Three Islands**, in the Package Manager's Samples tab. Both control their recordings from code.
- **MoodyBlues Recorder** prefab in `Packages/MoodyBlues/Prefabs`. Dragging it into a saved scene creates and links that scene's prefab library; in an unsaved scene, on first save.
- A warning when a duplicated scene shares another scene's prefab library.
- Objects tagged `Focus` can be followed in the web viewer. The tag is added to the project when it is missing. Export a scene again to show them.

### Changed

- **Every scene gets a new version.** The exporter's format version went up, so upload your scenes again.
- The export leaves out the meshes of disabled renderers and of LOD levels below LOD0.
- **Set Up This Scene** places an instance of the recorder prefab in a scene that has neither component.
- After a reconnect or dropped events, only what changed during the recording is sent again.
- In batch mode, a build waits for its scene uploads, for at most 10 minutes.
- The record key is left out of WebGL builds and of builds in which no scene records.
- Streaming start, stop and delta range notices are Runtime Profiler entries, no longer Console messages.

### Fixed

- The recorder records its own scene, not whichever scene is active.
- A second loaded recorder waits instead of taking over, and a scene change still records the new scene.
- Unchanged scales and positions outside the range are no longer sent, and so no longer clamped.
- WebGL players do nothing, with one log line, and building for WebGL warns.
- No out-of-range error for screen-space UI.

## [0.1.0] - 2026-12-21

First public release.

- Records transforms, spawns, deletes, show/hide, reparenting and `MoodyBluesLog` messages and streams them to MoodyBlues.
- Exports the scene as a GLB from the Editor and uploads it with the upload key.
- Keys are stored in a `.env` file (`MOODYBLUES_RECORD_KEY`, `MOODYBLUES_UPLOAD_KEY`).
- MoodyBlues > Set Up This Scene adds the two scene components.
- MoodyBlues > Install UnityGLTF installs the exporter dependency without a scoped registry.
- Project Settings > MoodyBlues is rebuilt: masked keys with Add/Replace/Remove, both keys tested when the page opens, where the .env is saved and whether git ignores it, the active scene's recorder and upload state with Set up scene and Upload scene, and the tools in foldouts.
