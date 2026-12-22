# Three Islands

A small sandbox: three islands, one ship and a bed on each island. Wake up, do whatever you like, and go to sleep when you have had enough. Each day is one recording. There is nothing you have to do.

## Requirements

- A project that uses the Universal Render Pipeline (URP)
- The Input System and Unity UI packages, with Active Input Handling set to the Input System or to both

## Play

Open `Islands.unity` and press Play. You need no account or keys to play.

| | Keyboard and mouse | Gamepad |
|---|---|---|
| Move, run | WASD, Shift | Left stick, press the stick |
| Look | Mouse (click to capture, Esc to release) | Right stick |
| Jump | Space | Y |
| Interact, pick up | E | A |
| Put down | Q | B |
| Throw | Left click | X |

To sail, use the ship's wheel: W and S set the sail, A and D steer.

A few things to try: dig where the planks cross, decorate the big tree, light the lanterns on Hollow Isle, and find out what fits in a cannon.

## Record

1. Paste your keys in **MoodyBlues > Settings**.
2. With the scene open, choose **MoodyBlues > Export This Scene**. Repeat this after changing the scene or its prefabs.
3. Press Play and wake up. The recording stops after you go to sleep, and **Play again** appears once it is safely stored.
4. Open your project on MoodyBlues. The recording is called "Islands" and tagged `sample`.

Sound, the on-screen interface, post-processing and the fade to black are not part of a replay.

## Read the code

| Start with | To learn |
|---|---|
| `Shared/SampleRecording.cs` | Starting and stopping a recording. Copy this one into your game |
| `Core/IslandsGame.cs` | The shape of a day, from waking to sleeping |
| `Core/Interactable.cs`, `Player/Interactor.cs` | How everything you can use works the same way |
| `Shared/Carryable.cs`, `Shared/CargoSpot.cs` | Carrying things and putting them on the ship or the train |
| `Sailing/Ship.cs` | A vehicle that carries the player by parenting |
| `Shared/Sleeper.cs` | Stopping distant animation, which keeps recordings small |
| `Shared/DayJournal.cs` | Log markers on the replay's timeline |

Models by Kenney, CC0. See `CREDITS.md`.
