# Splendid Angels

A 2D action game for Windows and Mac. Play as Lulu or Dominique and free a city from bullying, pollution and loneliness, by fighting the shades or by calming them, and by helping the people they hurt.

There are 10 missions and 3 boss fights in three districts. Lulu brings the streets back in black-and-white ink and Dominique in full colour, and the ending shows the city you made.

## Run it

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

Install the export templates in Godot, then use Project > Export. The Windows and Mac presets are ready. The Mac app is not notarised, so macOS asks before opening it on another computer.
