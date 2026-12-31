# Splendid Angels

A 2D action game for Windows and Mac. Play as Lulu or Dominique and free a city from bullying, pollution and loneliness, by fighting the shades or by calming them, and by helping the people they hurt.

There are 10 missions and 3 boss fights in three districts. Lulu brings the streets back in black-and-white ink and Dominique in full colour, and the ending shows the city you made.

## Download

| Mac | Windows |
| --- | --- |
| [Download for Mac](https://github.com/RolandCsibrei/SplendidAngels/releases/latest/download/SplendidAngels-Mac.zip) | [Download for Windows](https://github.com/RolandCsibrei/SplendidAngels/releases/latest/download/SplendidAngels-Windows.zip) |
| Apple silicon and Intel, macOS 11 or newer | 64-bit Windows |

You do not need Godot or .NET to play. All versions are on the [releases page](https://github.com/RolandCsibrei/SplendidAngels/releases).

**Open it on a Mac.** The app is not notarised by Apple, so macOS blocks it the first time:

1. Unzip the file and try to open Splendid Angels. Close the warning.
2. Open System Settings, choose Privacy & Security, and scroll down to Open Anyway.
3. Click Open Anyway, then confirm with Open. After that it opens with a double-click.

Apple describes these steps in [Safely open apps on your Mac](https://support.apple.com/en-us/102445). Only do this for a copy you downloaded from this page.

**Open it on Windows.** Unzip the whole folder, keep the files together, and run `SplendidAngels.exe`. Windows may warn about an unknown publisher. If it does, choose More info and then Run anyway.

## Run it from the source

You need Godot 4.8 .NET and a .NET SDK, version 10 or newer. Import `godot_game/splendid-angels/project.godot` in Godot and press Play.

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Move and aim | WASD or arrows | Left stick or D-pad |
| Jump, hold to glide | Space | A |
| Dash | Shift | B |
| Skills 1 to 4 | J K L ; | X, Y, RB, RT |
| Hold to help instead of fight | E | LT |
| Call Kiwi or Bruno: tap to fight, hold for a shield | Q | LB |
| Pause, with a list of skills | Esc | Start |

All buttons can be changed under Settings. The game saves after every mission.

## How it works

- Every shade has one bar. Damage and calm both fill it, and whichever did more decides how it ends.
- A destroyed shade lets its person run home. A calmed shade's person stays, heals you and can open a door.
- Freeing shades and helping people fills the golden Splendour bar, which calls the animal.
- XP gives levels, and each level gives one upgrade point.

## Change it

| What | Where, inside `godot_game/splendid-angels` |
| --- | --- |
| The angels' speed, stamina, colours and skills | `data/lulu.tres`, `data/dominique.tres` |
| Missions, texts and boss endings | `data/missions/*.txt`, explained in the README there |
| What each skill does | `src/Skills` |
| Shades and bosses | `src/Shades` |
| Rules without Godot: XP, saving, the shades' bar | `src/Rules` |
| A plain room to try movement in | run `scenes/levels/test_room.tscn` with F6 |

All drawings are made by code, in `src/Art` and next to the things they show. All sound and music comes from `tools/make_audio.py`, which needs Python, numpy and ffmpeg. You can also replace the files in `audio` with your own under the same names.

## Test the rules and maps

```
dotnet test tests/SplendidAngels.Tests
```

## Export

Install the export templates in Godot, then use Project > Export. The Windows and Mac presets are ready. For the download links above, zip the builds as `SplendidAngels-Mac.zip` and `SplendidAngels-Windows.zip` and attach both to a new GitHub release. The links always point to the latest release.
