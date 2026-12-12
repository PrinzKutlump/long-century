// GD17v (#1120, B208): write the campaign view answer key for the Godot screens, from the frozen JS engine.
// Read-only: loads the engine sources in a sandbox like tools/export_data.mjs, never changes src/. Usage:
//   node tools/export_view_fixture.mjs            write godot/tests/fixtures/campaign_view_seed7.json
//   node tools/export_view_fixture.mjs --check    exit 1 if the fixture differs from a fresh export
// The game plays seed 7 as nation SWI for 1200 months (the same month loop as test_export_data.js and
// tools/state_dump.mjs), then the view is read with the JS campaignView() from src/turn.js.
// Field list and JS source lines: docs/GODOT_VIEW_CONTRACT.md.
import { writeFileSync, readFileSync, mkdirSync } from "node:fs";
import { dirname, join } from "node:path";
import { fileURLToPath } from "node:url";
import { loadEngine } from "./export_data.mjs";

export const ROOT = join(dirname(fileURLToPath(import.meta.url)), "..");
export const FIXTURE = join(ROOT, "godot/tests/fixtures/campaign_view_seed7.json");
export const SEED = 7, PLAYER = "SWI", MONTH = 1200;

// Same month loop as test_export_data.js (century.js: cardDefault for a pending card, advanceCampaign for a living player).
const RUN = `api.view = (player, seed, months) => {
 newGame(player, seed);
 while (G.t < months) {
  if (G.card) cardDefault();
  const month = G.t;
  if (player && G.c[player].alive) advanceCampaign(month); else monthTick();
  if (G.t !== month + 1) throw new Error("Month did not advance: " + month);
 }
 return campaignView();
};`;

// The fixture text: the view as JSON, keys in the order the JS builds them, one trailing newline.
export function buildFixture() {
 const view = loadEngine(RUN).view(PLAYER, SEED, MONTH);
 if (!view) throw new Error("campaignView() returned null: no player in the game");
 return JSON.stringify(view, null, 1) + "\n";
}

if (process.argv[1] && fileURLToPath(import.meta.url) === process.argv[1]) {
 const text = buildFixture();
  if (process.argv.includes("--check")) {
    let old = null;
    try { old = readFileSync(FIXTURE, "utf8"); } catch {}
    const same = old === text;
    console.log(same ? "campaign_view_seed7.json matches the JS engine" : "campaign_view_seed7.json is stale");
    process.exit(same ? 0 : 1);
  }
  mkdirSync(dirname(FIXTURE), { recursive: true });
 writeFileSync(FIXTURE, text);
 console.log(`wrote ${FIXTURE.slice(ROOT.length + 1)}`);
}
