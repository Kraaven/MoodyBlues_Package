---
title: Requirements and limits
description: Requirements and limits for recording with MoodyBlues.
---

## Requirements

Unity 6.6 (6000.6) or newer, Git installed on the computer (Unity needs it to install from a git URL), and a MoodyBlues account. The package also installs UnityGLTF.

## WebGL builds cannot record

A WebGL build cannot record. Record in the Editor or in a build for another platform.

## Game code in its own assembly

If your game code is in its own assembly definition, make it reference `MoodyBlues`. Without that, objects your code spawns and destroys are not recorded automatically.

## Tell your players

A recording captures how objects moved and what the game logged. You decide what your game records, and you are responsible for telling your players and for having the right to record them. Do not put personal data, passwords or secrets in logs, labels or tags. See the [Privacy Policy](https://moodyblues.kraaven.net/privacy).
