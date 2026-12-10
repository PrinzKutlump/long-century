#!/usr/bin/env node
// Read guard (AGT1, #712): refuse whole-file reads of src/*.js and point at tools/fn.py.
// PreToolUse hook for Read and Bash; line-range reads and everything else pass through.
let raw = "";
process.stdin.setEncoding("utf8");
process.stdin.on("data", (d) => (raw += d));
process.stdin.on("end", () => {
  const deny = (reason) =>
    process.stdout.write(
      JSON.stringify({
        hookSpecificOutput: {
          hookEventName: "PreToolUse",
          permissionDecision: "deny",
          permissionDecisionReason: reason,
        },
      }),
    );
  let input;
  try {
    input = JSON.parse(raw);
  } catch {
    return; // a malformed hook payload must not break the session
  }
  const tool = input.tool_name || "";
  const ti = input.tool_input || {};
  const path = String(ti.file_path || "").replace(/\\/g, "/");
  const isSrcJs = /(^|\/)src\/[^/]+\.js$/.test(path);
  const hasRange = Number(ti.offset) > 0 || Number(ti.limit) > 0;
  if (tool === "Read" && isSrcJs && !hasRange) {
    deny(
      `Whole-file read of ${path} is blocked (CLAUDE.md source rule). ` +
        `Use "python3 tools/fn.py <name> [file]" for one function, or grep -n then Read with offset and limit.`,
    );
    return;
  }
  const command = String(ti.command || "");
  if (tool === "Bash" && /\bcat\b[^;&|]*[\s"'=/]src\/[^\s;&|]+\.js/.test(command)) {
    deny(
      "cat of a whole src/*.js file is blocked (CLAUDE.md source rule). " +
        `Use "python3 tools/fn.py <name> [file]" or grep -n plus sed -n 'A,Bp'.`,
    );
  }
});
