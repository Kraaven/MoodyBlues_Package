---
title: Keys and the .env file
description: The record key and the upload key, where they are kept, and how the record key gets into builds.
---

**Connect the project once.** Open *MoodyBlues > Settings* (the same page as Project Settings >
MoodyBlues) and use *Add* beside each key to paste the record key and the upload key from the project's page in the
dashboard. The page tests both keys when it opens and after each change (*Test again* repeats it; the answers are
remembered per key for the Editor session) and says, for each, which project it belongs to or what is wrong. Keys are
only ever shown masked (`mbr_••••••`). *MoodyBlues > Test Connection* shows the same answers in a dialog.

Each project has two keys, the record key and the upload key (the dashboard and this settings page call them that and nothing else):

| Key | Looks like | Stored | Can do |
|---|---|---|---|
| **Record** | `https://mbr_...@your-domain` | `MOODYBLUES_RECORD_KEY` in the project's `.env` file (or the environment variable of the same name, which wins). Player builds carry it in a generated asset (below). **Do not commit `.env`.** | Start recordings. Nothing else. |
| **Upload** | `https://mbu_...@your-domain` | `MOODYBLUES_UPLOAD_KEY` in the same `.env` file (or the environment variable, which wins). Editor only: never under `Assets/`, never in a build. **Do not commit it.** | Check and upload scenes. |

**The `.env` file**. The lookup starts at the
Unity project folder (the one holding `Assets/`) and goes up through its parents, nearest first,
stopping before the user's home folder and the filesystem root, which are never read or written.
The first `.env` found is used for reading and writing; with none, saving a key creates one in the
project folder. Writing changes only our own line (every other line, comment, the order and the
newline style stay), replaces the file atomically, and appends `.env` to the `.gitignore` in that
folder (or, if there is none, the enclosing git repository's) when it does not ignore it yet. It
never creates a `.gitignore`; it warns instead, and warns when the `.env` is already tracked by git.
In the Editor, including Play mode, the keys are read from the `.env` directly.

**Keys in a Player build.** The `.env` is not in a build, but a build needs the record key. Before
every Player build `MoodyBluesBuildKey` (`Editor/Core`, an `IPreprocessBuildWithReport`) writes
`Assets/MoodyBluesGenerated_DoNotCommit/Resources/MoodyBluesProjectSettings.asset`, holding the
record key and nothing else, and deletes the whole folder when the build ends, including after a
failed or cancelled one; if the Editor is closed mid-build, it is deleted when the Editor next loads.
The folder has its own `.gitignore` that ignores everything in it. The upload key is never read by
that step, and the asset has no field for it.

- Each key is set for the whole Unity project, not per scene. Pasting the wrong
  kind into a field is reported, with which kind it is.
- Plain `http://` is accepted only for `localhost`, `127.0.0.1` and `::1`; anything else needs
  `https://`. The client sends a key, or the stream token, only to the key's own
  host and port, over the matching secure scheme (`wss` for `https`). A `webSocketUrl` or
  `sceneUploadUrl` that points elsewhere is refused, with a log saying so.
- The record key ships inside builds, so anyone with a build can extract it and start junk
  recordings. It cannot read or change anything else. Tell your players they are being recorded.
  Rotate it in the dashboard if a build leaks; rotating locks out every build that has the old key, so paste the new key and
  rebuild. The upload key can replace the scenes the replays use, which is why it stays on
  developer machines and CI.
- Without a record key nothing is recorded, and the scene config inspector, the
  build and *Validate Scenes* say so. A build made without one warns. Without an upload key,
  scenes cannot be uploaded: a build with *Export Scene on Build* on still succeeds, saves the
  exports and warns; set the key and use *Upload Pending Exports*.
