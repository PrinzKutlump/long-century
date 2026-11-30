"use strict";

const { readFileSync } = require("node:fs");
const { join } = require("node:path");

function readBuiltSource(file = process.env.LC_BUILD || join(__dirname, "../dist/lc-app-bundle.js")) {
 const text = readFileSync(file, "utf8");
 // Explicit paths to legacy saves' companion builds remain supported.
 if (file.endsWith(".html")) return text.match(/<script>([\s\S]*)<\/script>/)[1];
 return text;
}

module.exports = { readBuiltSource };
