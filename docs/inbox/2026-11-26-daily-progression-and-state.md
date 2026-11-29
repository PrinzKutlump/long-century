# Request: Daily progression and state management

- Date: 2026-11-26
- Channel: heard in AI Studio

## Owner Ask (Owner's own words):
"plan for a daily progression instaed of pne month turn"
"Refactor the game engine's date logic in src/engine/state.ts to handle daily increments instead of monthly turns, updating the state interface to track the exact date including day, month, and year."
"Create the core game state management in src/engine/state.ts, defining a State interface that tracks treasury, current date, country, and basic power ranking, including a helper function to advance the game month by month."
"Create src/main.js and implement the logic to import the state from src/engine/state.ts and update the DOM elements in index.html (like #val-treasury and #val-date) when the game state changes."
"Create the main UI structure in index.html, adding placeholders for the treasury and current date, and include a basic layout container to display these state values dynamically."

## Status in AI Studio workspace:
- Code written and tested in local workspace:
  - `src/engine/types.ts`: State interface, CalendarDateState with exact day, month, year.
  - `src/engine/state.ts`: daily increment logic, leap year calculation, initial state management.
  - `src/main.js`: imports state and synchronizes DOM.
  - `index.html`: layout container and placeholders (#val-treasury, #val-date).
- All code exists in local container, but needs to be exported via zip / PR branch to GitHub so Claude and Codex can see and review it.
