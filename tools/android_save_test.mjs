// Run against the installed debug APK, with its WebView debug socket enabled.
import assert from "node:assert/strict";
import { execFileSync } from "node:child_process";
import { setTimeout as delay } from "node:timers/promises";

const app = "com.longcentury.strategy";
const adb = (...args) => execFileSync("adb", args, { encoding: "utf8", timeout: 20_000 }).trim();

async function connect() {
  adb("shell", "am", "start", "-W", "-n", app + "/.MainActivity");
  const pid = adb("shell", "pidof", app);
  const port = adb("forward", "tcp:0", "localabstract:webview_devtools_remote_" + pid);
  try {
    for (let attempt = 0; attempt < 40; attempt++) {
      try {
        const targets = await fetch("http://127.0.0.1:" + port + "/json/list", {
          signal: AbortSignal.timeout(1000)
        }).then(response => response.json());
        const page = targets.find(target => target.type === "page" && target.url.startsWith("https://localhost"));
        if (page) {
          const socket = new WebSocket(page.webSocketDebuggerUrl);
          await new Promise((resolve, reject) => {
            socket.addEventListener("open", resolve, { once: true });
            socket.addEventListener("error", reject, { once: true });
          });
          return {
            evaluate: expression => evaluate(socket, expression),
            close() {
              socket.close();
              adb("forward", "--remove", "tcp:" + port);
            }
          };
        }
      } catch (error) {
        if (attempt === 39) throw error;
      }
      await delay(500);
    }
    throw new Error("Android game WebView did not load");
  } catch (error) {
    adb("forward", "--remove", "tcp:" + port);
    throw error;
  }
}

function evaluate(socket, expression) {
  return new Promise((resolve, reject) => {
    const id = 1; // Calls use this socket sequentially.
    const timeout = setTimeout(() => {
      socket.removeEventListener("message", onMessage);
      reject(new Error("WebView evaluation timed out"));
    }, 30_000);
    function onMessage(event) {
      const reply = JSON.parse(event.data);
      if (reply.id !== id) return;
      clearTimeout(timeout);
      socket.removeEventListener("message", onMessage);
      const failure = reply.error?.message || reply.result?.exceptionDetails?.exception?.description;
      if (failure || reply.result?.exceptionDetails) return reject(new Error(failure || "WebView evaluation failed"));
      resolve(reply.result.result.value);
    }
    socket.addEventListener("message", onMessage);
    socket.send(JSON.stringify({ id, method: "Runtime.evaluate", params: {
      expression, awaitPromise: true, returnByValue: true
    } }));
  });
}

async function waitFor(webview, expression) {
  for (let attempt = 0; attempt < 60; attempt++) {
    if (await webview.evaluate(expression)) return;
    await delay(500);
  }
  throw new Error("Timed out waiting for " + expression);
}

const ready = "typeof SAVES !== 'undefined' && !!document.querySelector('#start [data-a=pick]')";
const first = await connect();
try {
  await waitFor(first, ready);
  assert.equal(await first.evaluate("SAVES === window.SAVES_V2 && SAVES.stats().native"), true);
  await first.evaluate("document.querySelector('#start [data-a=pick][data-t=SWI]').click()");
  await waitFor(first, "SAVES.get('vic.autoM') && JSON.parse(SAVES.get('vic.autoM')).t === 0");
  // Include incompressible data in a valid campaign so every save exercises at least 1 MB.
  await first.evaluate(`G.saveProbe = Array.from({length: 30}, () => {
    const bytes = crypto.getRandomValues(new Uint8Array(30_000));
    return btoa(String.fromCharCode(...bytes));
  }).join(""); G.dom = daysIn(G.t); endDay();`);
  await waitFor(first, "SAVES.get('vic.autoM') && JSON.parse(SAVES.get('vic.autoM')).t === 1 && !UI.autosaveFailed");
  for (const slot of [1, 2, 3]) await first.evaluate(`slotSave(${slot})`);
  const sizes = await first.evaluate(`['vic.auto','vic.s1','vic.s2','vic.s3'].map(key =>
    new TextEncoder().encode(SAVES.get(key) || '').length)`);
  assert(sizes.every(bytes => bytes >= 1_000_000), `Expected four saves of at least 1 MB, got ${sizes}`);
} finally {
  first.close();
}

adb("shell", "am", "force-stop", app);
const restarted = await connect();
try {
  await waitFor(restarted, ready);
  const restored = 'G.player === "SWI" && G.t === 1 && G.saveProbe?.length === 1_200_000';
  for (const slot of [1, 2, 3]) {
    assert.equal(await restarted.evaluate(`newGame(null, 7); slotLoad(${slot}); ${restored}`), true);
  }
  assert.equal(await restarted.evaluate(`showStart(); ACT.cont(); ${restored}`), true);
  console.log("Android: monthly autosave and all three slots survived a full restart with saves over 1 MB");
} finally {
  restarted.close();
}
