# data/game: the game's data tables

These files are the source of the game's data. Edit them by hand (#1637, ledger B450).
They were first written by the retired JavaScript game (`tools/export_data.mjs`, GD6 #739); nothing writes them now.
The C# simulation (`sim/`) builds them into the game.

## After an edit

1. `python3 tools/check_game_data.py` finds broken JSON, broken `$ref` links and data that contradicts itself.
2. `dotnet test sim/LongCentury.Tests`. A value change can change the seed-7 hash (`tools/state_core_hash_cs.txt`);
   say the hash before and after in the pull request.
3. A change to a value changes how the game plays, so it needs the owner's yes.

While the files still equal what the old game would write, CI also compares the C# rules with the old game.
After the first edit to a value it prints that it skipped that comparison.

## What is here

- One file per table. `index.json` lists them in load order, with each table's name, kind and file.
  Its `file`, `engineFiles` and `ticket` fields only record where the data came from.
- `constants.json`: the single-number and single-string settings.
- A new table needs a file and a row in `index.json`.

## JSON conventions

Plain JSON, plus these markers where the game needs more than JSON has:

| Marker | Meaning |
|---|---|
| `{"$ref": "TABLE/key/0"}` | the same object as at that path. The object is written once, at its first place in load order; later places point to it. |
| `{"$fn": "<source>"}` | a rule written in C#; the old JavaScript source is kept beside its numbers. Editing it changes nothing. |
| `{"$set": [...]}` | a set |
| `{"$map": [[key, value], ...]}` | a map |
| `{"$num": "Infinity"}` | `Infinity`, `-Infinity` or `NaN` |
| `{"$undef": 1}` | an empty slot inside an array |
