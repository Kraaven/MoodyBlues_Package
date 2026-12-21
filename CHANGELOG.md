# Changelog

## [0.1.0] - 2026-12-21

First public release.

- Records transforms, spawns, deletes, show/hide, reparenting and `MoodyBluesLog` messages and streams them to MoodyBlues.
- Exports the scene as a GLB from the Editor and uploads it with the upload key.
- Keys are stored in a `.env` file (`MOODYBLUES_RECORD_KEY`, `MOODYBLUES_UPLOAD_KEY`).
- MoodyBlues > Set Up This Scene adds the two scene components.
- MoodyBlues > Install UnityGLTF installs the exporter dependency without a scoped registry.
- Project Settings > MoodyBlues is rebuilt: masked keys with Add/Replace/Remove, both keys tested when the page opens, where the .env is saved and whether git ignores it, the active scene's recorder and upload state with Set up scene and Upload scene, and the tools in foldouts.
