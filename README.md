# Comp 590 Final Project - Code Red

Code Red is a fire evacuation game for Meta Quest that we made for COMP 590. You play alone. You start in an office on the 5th floor of a burning building, and you have to get down to the street and call 911. Every floor teaches one fire safety rule. Mistakes cost points. Breathe in smoke, stand too close to a fire or get in the elevator and you're back at the start of that floor. There's no time limit, but a stopwatch runs from the start button to the 911 call, and your finished run goes on a local leaderboard (score first, then time).

Team: Ayush Kamath, Yuntian (Ben) Bi, Kenneth Lee, Noah Dericioglu.

## Requirements

- Unity 6000.5.9f1
- Universal Render Pipeline (URP)
- XR Interaction Toolkit 3.5.1 (with its Starter Assets sample)
- OpenXR, with the Meta Quest feature and Touch controller profiles enabled for Android
- A Meta Quest headset with Touch controllers

## Opening and running

1. Open the project folder in Unity Hub with Unity 6000.5.9f1.
2. Open the scene `Assets/Scenes/Code Red.unity`. It is the only scene enabled in Build Settings.
3. Switch the build platform to Android. That is the target the OpenXR loader is set up for.
4. Connect the Quest and use Build And Run.
5. In the game, grab the Start button in the 5th floor start room. That starts the stopwatch and the fire alarm.

## Controls (Meta Quest Touch)

| Input | Action |
| --- | --- |
| Left thumbstick | Walk (0.9 m/s), with a tunneling vignette for comfort |
| Right thumbstick | Snap turn, 30 degrees |
| Grip | Grab or select: cards, thermometer, extinguisher, phone receiver, doors, start button |
| Trigger (while holding) | Spray the extinguisher |
| Controller tip (poke) | Phone keypad and elevator call button |
| Right A (hold), or crouch for real | Crouch: lowers the view 0.65 m |
| Left Y | Show or hide the time and score HUD |
| Left Menu (hold 3 s) | Restart the run from anywhere |

In the editor you can also press C to crouch, or hold Backspace to restart.

Floors are connected by a glowing pad in each stairwell. Step on it and you land in the next floor's start room.

## Floors

| Floor | Built by | Rule | What happens |
| --- | --- | --- | --- |
| 5F | Ben | Leave your belongings | Glowing valuables (game, GPU, shoebox) cost 50 points each if you take them |
| 4F | Ayush | Check doors, only fight small fires | Use the thermometer on doors (hot door -50). Put out a fire with the extinguisher to unlock the exit door. A fake "Reward" is a -150 trap, the bonus is +100. Getting too close to a fire fails the floor |
| 3F | Noah | Stay low under smoke | Head above the smoke line (1.3 m) for 2 s, or standing too close to the fire, fails the floor |
| 2F | Noah | Never use the elevator | The elevator dings and opens. Stepping inside fails the floor. Take the stairs |
| 1F | Kenneth | Call 911 from outside | Dial 911 at the phone booth, hold the receiver to your ear, pick the right address. Wrong number or wrong address is -50 each |

Pick the right address on the phone and the run is over. You get the end leaderboard and a restart button.

## Where the code lives

- `Assets/Scripts/`: shared systems.
  - `GameManager.cs`: run state (floor, score, stopwatch, win). It raises the `FloorStarted` and `FloorFailed` events.
  - `GameRestart.cs`, `RestartButton.cs`: restart by reloading the scene.
  - `Leaderboard.cs`, `RunResults.cs`, `LeaderboardBoard.cs`: saved runs (`leaderboard.json` on the headset) and the start and end boards.
  - `ScreenOverlay.cs`: fades and on-screen messages.
  - `FloorTeleportTrigger.cs`: stair teleport pads.
  - Also doors, pickups, and the 4F thermometer and extinguisher scripts.
- `Assets/CodeRed/Noah/`: floors 3 and 2 (prefabs, scripts, audio, textures). `FloorFeatureInstaller.cs` adds the floor scripts at runtime and adds them again after a restart. `SOURCES.md` files list the outside models, textures and audio.
- `Assets/CodeRed/Telephone/`: the 1F phone booth and `EmergencyTelephone.cs` (dialing, receiver, address choice).
- `Assets/CodeRed/ayush/`: 4F materials.
- `Assets/CodeRed/Models/`, `Assets/CodeRed/Shaders/`: the building mesh, the pickup meshes, the pickup glow shader graph and the screen overlay shader.
- `Assets/Pictures/`: tip cards, signs and pickup textures.

The smoke, elevator and announcement scripts are the only ones that listen for `FloorStarted` and reset. The rest of the floor doesn't, so it's how you left it when you retry. Failing goes through `GameManager.FailFloor`: screen goes dark, you get a hint, you're back at the floor start, and `FloorStarted` fires again.

## Outside assets

- Building: "Japanese Local City | SampleA" by World3DWorks (Unity Asset Store)
- Phone booth: "DS UK Public Telephone" by Dan Sanderson (Unity Asset Store)
- Extinguisher spray: FX_Steam from "Simple FX - Cartoon Particles" by Synty Studios
- XR Interaction Toolkit Starter Assets, TextMesh Pro, URP
- Props and sounds from Poly Haven, OpenGameArt, BigSoundBank and Wikimedia Commons. The full list with authors and licenses is in the project report.
