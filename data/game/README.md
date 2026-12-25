# data/game: the game's data tables

These files are the source of the game's data. Edit them by hand (#1637, ledger B450).
They were first written by the retired JavaScript game (`tools/export_data.mjs`, GD6 #739); nothing writes them now.
The C# simulation (`sim/`) builds them into the game.

The phone map is drawn from `data/world/world.json`. A province's owner and a nation's name, colour and capital
are written in both places: change both. The check below fails if they differ.

## After an edit

1. `python3 tools/check_game_data.py` finds broken JSON, broken `$ref` links and data that contradicts itself.
2. `dotnet test sim/LongCentury.Tests`. A value change can change the seed-7 hash (`tools/state_core_hash_cs.txt`);
   say the hash before and after in the pull request. `NewGameMonthZeroTests` holds month-0 hashes too.
3. A change to a value changes how the game plays, so it needs the owner's yes.

While the files still equal what the old game would write, CI also compares the C# rules with the old game.
Once they differ, in a value or only in layout, it prints that it skipped that comparison.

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
