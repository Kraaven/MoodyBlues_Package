---
title: Troubleshooting
description: What to check when something does not work.
---

## A key does not work, or Test Connection fails

Check that the whole key was pasted, that it has not been rotated since (rotating replaces the key at once), and that the Editor can reach the server. The project must not be paused: when **Recording is paused** shows under **Recording and usage** in the project's settings, new recordings are refused.

## A recording never appears

The setup page (open it with **Continue setup** on the project page) shows how far things got. If Unity is connected but nothing is recorded, check that recording is not paused, and that your account is not at a limit (recordings per day, recordings at once, storage); **Recording and usage** in the project's settings shows them.

## A recording says it is waiting for its scene

It was recorded in a version of the scene that was never uploaded. Upload that version from Unity with **MoodyBlues > Export This Scene** and the replay is built automatically.

## The replay could not be built

Open the recording; the message says why. The **Rebuild replay** button on that page tries again. If it keeps failing, send the recording's short id (like #3f9c2a) to [support.moody.blues@gmail.com](mailto:support.moody.blues@gmail.com).

## The recording did not end cleanly

The game stopped streaming without ending the recording: a crash, a kill, or a lost connection. Everything up to that point is there; the end may be missing.

## Some objects are in the wrong place

The Recording details window counts **hard clamps**: transforms that were outside the configured ranges. Raise the ranges in the scene config in Unity and record again.

## The 3D view is not available

The browser could not create a WebGL context. Turn on hardware acceleration, or try another browser. The lists and windows still work without it.

## A share link says it is not available

Its owner made it private, reset it, deleted the recording, or it expired. Ask for a new link.

## An embedded recording says embedding is turned off

Open **Share this recording**, and switch on **Allow embedding**. The embed code is shown beneath it.

## I cannot sign up

If sign-up is open, use [Sign up](https://moodyblues.kraaven.net/register). If it says sign-up is by invitation, write to [support.moody.blues@gmail.com](mailto:support.moody.blues@gmail.com) to ask for an invite, then use the link in the email, or open the [invitation page](https://moodyblues.kraaven.net/invite) and enter the code from it.

## The data export did not start

An export is already being prepared if a tab opens with an error. Wait a few minutes and try again from the Account page.
