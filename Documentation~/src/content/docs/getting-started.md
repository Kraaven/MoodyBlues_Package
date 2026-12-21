---
title: Getting started
description: Install the package, connect your project, and make your first recording.
---

## 1. Create a project

One project per Unity game. It holds every scene you upload and every recording made in them. Open its settings to see its two keys: the *record key*, which is built into game builds and can only record, and the *upload key*, which stays with your developers and uploads scenes.

## 2. Install the package

In Unity, open **Window > Package Manager**, press **+**, choose **Install package from git URL** and paste `https://github.com/Kraaven/MoodyBlues_Package.git`. Git must be installed on your computer. MoodyBlues then asks to install UnityGLTF; choose **Install**. It needs Unity 6.6 (6000.6) or newer.

## 3. Connect Unity

In Unity, open **MoodyBlues > Settings**, click **Add** beside each key and paste it; the page tests both keys at once and shows the project each belongs to. Unity keeps both in a `.env` file (`MOODYBLUES_RECORD_KEY` and `MOODYBLUES_UPLOAD_KEY`) in the Unity project folder, or in the nearest parent folder that already has one, and adds it to `.gitignore` if there is one. Keep that file out of version control. Each teammate pastes the keys once. For more, see [keys and the .env file](/MoodyBlues_Package/guides/keys/). In CI, set the same two environment variables. The record key is also built into every game build, so anyone can extract it from a build; it can only record.

## 4. Set up the scene

Open the scene you want to record and choose **MoodyBlues > Set Up This Scene**. **Validate Scenes** in the MoodyBlues menu warns about anything that cannot be replayed faithfully.

## 5. Upload the scene

Save the scene, then choose **MoodyBlues > Export This Scene** to upload it. Scenes are also uploaded automatically at build time. Each upload becomes a numbered version of the scene (v.001, v.002, and so on); a recording is always replayed on the version it was made in.

## 6. Record and replay

Press Play in the Editor, or run a build that has the record key. The recording appears in the **Recordings** section of the project page; when it ends the replay is built, and you can open it in 3D. The setup page, which **Continue setup** on the project page returns to, ticks each of the first three steps off by itself.
