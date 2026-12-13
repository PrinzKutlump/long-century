# STATE1: a state layer between province and nation (design, ticket #816)

**Owner decision needed before any code.** Like Victoria 2, a state groups neighbouring provinces of one region.

**Options**
1. **Full state layer.** Factories, administration, governors, unrest, and colonial status move to the state. Peace deals can take whole states or single provinces. Largest change.
2. **States for display and peace only.** Provinces still hold the rules; states group them for the map and treaties. Smaller change.
3. **No state layer for 1.0.** Keep province and nation only.

**Pros and cons**
- Option 1 is the Victoria 2 feel and gives real split-state play, but it changes many numbers and the seed-7 hash.
- Option 2 gives the split-state look with far less risk to balance.
- Option 3 saves time but drops the feature.

**Recommendation:** Option 2 first, then option 1 after 1.0 if you want it.

**Waits on:** the 415-province shapes (#854, #862), which come after the port.
