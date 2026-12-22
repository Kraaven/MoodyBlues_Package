# The Rising Dungeon

A small game that shows how to record a session with MoodyBlues. A dungeon generated from a seed rises
around you. Find the diamond, run back to the portal while the floor collapses behind you,
and leave. A run takes a few minutes. The same seed always builds the same dungeon.

## Requirements

- Unity 6.6 or newer
- A URP project
- The **Input System** package, active as the input handling
- **Unity UI** (uGUI)
- The **MoodyBlues** package

## Play

1. Import the sample, or copy this folder into your project's `Assets`.
2. Open `Dungeon.unity` and press **Play**.
3. Type a seed or keep the one shown, walk to the book and press **E**.

No keys or network are needed to play. The HUD then says "Not recording".

| Action | Keyboard and mouse | Gamepad |
|---|---|---|
| Move | WASD or arrows | Left stick |
| Attack | Click or J | X |
| Dodge | Space | B |
| Interact | E | A |
| Start from the seed box | Enter | Start |
| Same seed again (end card) | R | Y |
| New dungeon (end card) | E | A |

## Record a run

1. **MoodyBlues > Settings**: paste your project's record key and upload key.
2. With `Dungeon.unity` open, choose **MoodyBlues > Export This Scene**. This uploads the scene and its
   prefabs. Do it again whenever you change either.
3. Press **Play** and start a run. A red dot shows while it records.
4. Open your project on MoodyBlues and pick the newest recording called `Dungeon`, tagged `sample`.

Recording starts when you press E at the book and stops two seconds after you escape or lose.

## What the replay shows

**It shows** the dungeon rising, your rogue and the skeletons with their animations, doors, chests, coins,
breakables, spikes, the diamond on your back, the collapse, and the log markers along the timeline.

**It does not show** sound, the HUD and minimap, the camera of the game, changes of light or colour, or
walls that the game hides to keep you in view. In the replay you look around with your own camera.

## How it works

Start with `Scripts/Game/DungeonGame.cs`, which runs the order of events.

| Read | To learn |
|---|---|
| `Game/SampleRecording.cs` | Starting and stopping a recording yourself, with a label and a tag. Copy this into your game |
| `Game/DungeonGame.Events.cs`, `DungeonGame.Endings.cs` | `MoodyBluesLog` markers |
| `Layout/DungeonGenerator.cs`, `WfcSolver.cs` | Wave function collapse on a grid, with a retry when the result is too small |
| `Planning/DungeonPlanner.cs` | Turning a layout into a list of things to spawn |
| `World/RingSpawner.cs` | Spawning hundreds of prefabs a few per frame |
| `World/CollapseDirector.cs` | The front that brings the floor down behind you |
| `Characters/SkeletonDirector.cs` | Path finding without NavMesh, and a limit on how many skeletons are awake |

Four habits make a game record well, and this sample follows them:

- **Spawn, destroy, `SetActive` and `SetParent` from your own assembly**, which references `MoodyBlues`
  in its assembly definition. That is how the recorder sees them.
- **Show state with objects.** Spikes are raised by moving a mesh and an effect is a small pooled model.
  Particles and material swaps would be missing from the replay.
- **Reuse what repeats.** Object IDs are never reused within a scene, so effects are pooled.
- **Never depend on the recording.** `MoodyBluesSessionManager.Instance` may be null.

Tell your players when you record them.

## Credits

See `CREDITS.md`. All models are CC0.
