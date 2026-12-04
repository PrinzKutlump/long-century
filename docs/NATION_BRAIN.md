# Nation brain: goals and character data (NB1, #567, B94)

Every nation is played by the same evaluator (AI1, #568). What differs is data, in `src/data/nation_brain.json`: goals with weights and year windows, rivals, friends, and five temperament values (ambition, caution, trade, prestige, ideology). Rule 1 holds: no nation has its own code path.

- 22 nations: the great powers and the main smaller states of 1836.
- Goal vocabulary is shared (12 goals). A goal is active only between its `from_year` and `to_year`.
- Temperament values run 0 to 1. Weights run 0 to 10.
- The file is not read by the engine yet, so the state hash does not change. AI1 will read it; NB2 (war warning meter) will show its reasons to the player.
- Check: `node test_nation_brain.js`.

Sources are general history (national unification, the Eastern Question, free trade policy); no copied text.
