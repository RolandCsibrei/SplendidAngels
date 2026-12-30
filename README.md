# Splendid Angels

A 2D action game for Windows and Mac. Play as Lulu or Dominique and take on everyday evils by fighting them or by helping the people they hurt.

This is milestone 1: both angels moving around one grey test room, drawn with placeholder shapes.

## Run it

You need Godot 4.8 .NET and a .NET SDK, version 10 or newer. Import `godot_game/splendid-angels/project.godot` in Godot and press Play.

| Action | Keyboard | Gamepad |
| --- | --- | --- |
| Move and aim the dash | WASD or arrows | Left stick or D-pad |
| Jump, hold to glide | Space | A |
| Dash | Shift | B |
| Swap angel | Tab | Back |
| Hide who is playing | H | |
| Back to the choice screen | Esc | Start |

## Tune the angels

Open `data/lulu.tres` or `data/dominique.tres` in Godot and change the values in the inspector. Both angels share the same code, so every difference between them is in these two files.

## Test the rules

```
dotnet test tests/SplendidAngels.Tests
```
