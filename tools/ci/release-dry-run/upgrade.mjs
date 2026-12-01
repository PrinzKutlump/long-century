import assert from "node:assert/strict";
import { execFileSync } from "node:child_process";
import { setTimeout as delay } from "node:timers/promises";

const app = "com.longcentury.strategy";
const adb = (...args) => execFileSync("adb", args, {encoding: "utf8", timeout: 20_000}).trim();
adb("shell", "am", "start", "-W", "-n", app + "/.MainActivity");
const port = adb("forward", "tcp:0", "localabstract:webview_devtools_remote_" + adb("shell", "pidof", app));
let socket;
let id = 0;

async function evaluate(expression) {
  const request = ++id;
  const reply = await new Promise((resolve, reject) => {
    const timer = setTimeout(() => {
      socket.removeEventListener("message", receive);
      reject(new Error("WebView evaluation timed out"));
    }, 10_000);
    function receive(event) {
      const data = JSON.parse(event.data);
      if (data.id !== request) return;
      socket.removeEventListener("message", receive);
      clearTimeout(timer);
      resolve(data);
    }
    socket.addEventListener("message", receive);
    socket.send(JSON.stringify({id: request, method: "Runtime.evaluate", params: {expression, returnByValue: true}}));
  });
  assert(!reply.error && !reply.result.exceptionDetails, JSON.stringify(reply));
  return reply.result.result.value;
}

async function waitFor(expression) {
  for (let n = 0; n < 60; n++) {
    if (await evaluate(expression)) return;
    await delay(500);
  }
  throw new Error("Timed out waiting for " + expression);
}

try {
  for (let n = 0; n < 60; n++) {
    const targets = await fetch("http://127.0.0.1:" + port + "/json/list", {
      signal: AbortSignal.timeout(1000)
    }).then(r => r.json()).catch(() => []);
    const target = targets.find(t => t.type === "page" && t.url.startsWith("https://localhost"));
    if (target) {
      socket = new WebSocket(target.webSocketDebuggerUrl);
      await new Promise((resolve, reject) => {
        socket.addEventListener("open", resolve, {once: true});
        socket.addEventListener("error", reject, {once: true});
      });
      break;
    }
    await delay(500);
  }
  assert(socket, "Missing WebView");
  await waitFor("typeof SAVES !== 'undefined' && !!document.querySelector('#start [data-a=pick]')");
  if (process.argv[2] === "save") {
    await evaluate("ACT.pick({t:'SWI'}); endMonth(G.t); slotSave(1)");
    await waitFor("!!SAVES.get('vic.s1') && !!SAVES.get('vic.s1m')");
    assert.equal(await evaluate("G.t"), 1);
  } else {
    await waitFor("!!SAVES.get('vic.s1')");
    await evaluate("slotLoad(1)");
    assert.equal(await evaluate("G.player === 'SWI' && G.t === 1"), true);
  }
} finally {
  socket?.close();
  adb("forward", "--remove", "tcp:" + port);
}
