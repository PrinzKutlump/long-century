# Century ledger milestones (data/history)

`milestones.csv` lists 44 real-history milestones from 1836 to 1936 that the game can detect from its own state (WOW5, ticket #191). The history director uses it to show the real year next to the year the player's game reaches the same event.

Columns:
- `id`: short unique key, lowercase, nation prefix where useful.
- `name`: the milestone in plain English.
- `real_year`, `real_month`: the historical date (month is 1-12; the day is in `short_note` where known).
- `nation_or_region`: who the milestone belongs to; "World" marks world firsts.
- `detectable_by`: a plain game condition that would fire the milestone.
- `short_note`: one-line paraphrase of the event, under 15 words.
- `source_url`: the page the date was checked against.

Dates were checked on 28 Nov 2026 with web search. Some month-only checks rest on a page title or search snippet; see the ticket for the list to re-verify. Hero-nation coverage: Punjab/Sikh Empire has 4 rows, one short of the target of 5.
