# Mission files

Each mission is one text file: lines of `key: value`, then `map:`, then the street drawn in characters.
One character is one tile of 80 pixels. An angel jumps two tiles high, and about four tiles far without gliding.

Save the file and press play in Godot: there is nothing to convert or import.
`dotnet test` in the `tests` folder checks every map for mistakes.

## Texts

| Key | Meaning |
|---|---|
| `title`, `intro` | Shown on the city map and when the mission starts |
| `outro` | Shown with the results |
| `sign 1` ... `sign 9` | Text for the sign with that number |
| `sign 1 lulu`, `sign 1 dominique` | The same, when each angel should read something else |
| `boss` | `rumour`, `smog` or `hush` |
| `calmed`, `destroyed` | The two endings of a boss fight |

Write an action name in braces, such as `{jump}` or `{skill_1}`, and the player sees the button for it.

## Tiles

| Tile | Meaning | | Tile | Meaning |
|---|---|---|---|---|
| `.` | Air | | `m` | Murmur (flies, picks on people) |
| `#` | Ground and walls | | `e` | Echo (armoured, answers back) |
| `=` | Wooden ledge, can be jumped through | | `r` | Crowd (a ring around one person) |
| `~` | Sludge, hurts to stand in | | `s` | Sludge shade (throws globs) |
| `b` | Torn bridge, can be mended | | `f` | Fume (flies, rings of smoke) |
| `I` | Cracked ice, opened by violin or red pencil | | `v` | Fade (nearly invisible) |
| `D` | Door, opened by a helper | | `h` | Hollow (silences music near it) |
| `P` | Start | | `X` | Boss |
| `E` | Gate to the end | | `c` | Chimney, for the Smog |
| `C` | Lamp, the place to wake up after fainting | | `p` | Frightened person |
| `o` | Sketch to collect | | `1`-`9` | Sign |

Do not put `h` close to `I`: Lulu would need her violin where it is silent.
