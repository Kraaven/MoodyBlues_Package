<picture>
  <source media="(prefers-color-scheme: dark)" srcset="Documentation~/src/assets/mark-dark.svg">
  <img src="Documentation~/src/assets/mark-light.svg" alt="MoodyBlues" width="72">
</picture>

# MoodyBlues for Unity

MoodyBlues records your Unity play sessions and streams them to the MoodyBlues service. You then scrub through each one as a 3D replay in your browser, with no video, no game build and no Unity needed to watch it.

[Try it](https://moodyblues.kraaven.net) · [Documentation](https://kraaven.github.io/MoodyBlues_Package/) · [Get started](https://kraaven.github.io/MoodyBlues_Package/getting-started/)

## Requirements

- Unity 6.6 (6000.6) or newer
- Git installed and on your PATH (Unity needs it to install packages from a Git URL, and to install UnityGLTF)
- A MoodyBlues account and a project in the dashboard, which gives you a record key and an upload key

## Install

1. In Unity: **Window > Package Manager > + > Install package from git URL...**
2. Enter `https://github.com/Kraaven/MoodyBlues_Package.git` and click **Install**.
3. When Unity asks "MoodyBlues needs UnityGLTF to export scenes. Install it now?", click **Install**. (You can do it later with **MoodyBlues > Install UnityGLTF**.)

## Set up in 4 steps

1. **Add your keys.** Open **MoodyBlues > Settings** and click **Add** beside each key to paste it from your project's page in the dashboard.
2. **Set up the scene.** Open your scene, then drag **MoodyBlues Recorder** from **Packages/MoodyBlues/Prefabs** into it, or choose **MoodyBlues > Set Up This Scene**. Save the scene.
3. **Upload the scene.** Choose **MoodyBlues > Export This Scene**. Do this again whenever you change the scene.
4. **Play.** Press Play or make a build. Recordings appear in the dashboard.

The [full guide](https://kraaven.github.io/MoodyBlues_Package/getting-started/) explains each step.

## Samples

Import them from the package's **Samples** tab in the Package Manager. Both need a URP project with the Input System.

- **The Rising Dungeon**: a new dungeon every run, which collapses behind you when you take the diamond.
- **Three Islands**: a sandbox with a ship, recorded from waking up to going to sleep.

[How to play and record them](https://kraaven.github.io/MoodyBlues_Package/guides/samples/)

## Before you ship a build

- **Do not commit `.env`.** It holds your two keys. MoodyBlues adds it to your `.gitignore`.
- **The record key ships in your builds and can be extracted.** It can only start recordings. The upload key never goes into a build.
- **Tell your players they are being recorded.** You are responsible for any consent you need.
- **WebGL builds cannot record.**

More in [keys](https://kraaven.github.io/MoodyBlues_Package/guides/keys/) and [limits](https://kraaven.github.io/MoodyBlues_Package/limits/).

## Working on the documentation

The site is in `Documentation~` ([Starlight](https://starlight.astro.build)), and a push to `main` publishes it. To preview it, run `npm ci` and `npm run dev` there.

## License

MIT. See `LICENSE`.
