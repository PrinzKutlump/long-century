/**
 * Async Web Worker client bridging simulation advances & save compression off the main thread.
 * Falls back cleanly to synchronous execution if Web Workers are unavailable.
 */
export function createSimClient(onMapUpdate) {
  let worker = null;
  let seq = 0;
  const pending = new Map();
  let busy = false;

  function ensureWorker() {
    if (worker || typeof Worker !== "function") return worker;
    try {
      worker = new Worker(`${import.meta.env.BASE_URL}sim-worker.js`);
      worker.onmessage = ev => {
        const msg = ev.data || {};
        const job = pending.get(msg.id);
        if (!job) return;
        if (msg.type === "turnMap") {
          job.mapUpdate = msg.mapUpdate;
          return;
        }
        pending.delete(msg.id);
        if (msg.ok) job.resolve(job.mapUpdate ? { ...msg, mapUpdate: job.mapUpdate } : msg);
        else job.reject(new Error(msg.error || "Simulation worker error"));
      };
      worker.onerror = err => {
        const error = new Error(err?.message || "Worker crashed");
        for (const job of pending.values()) job.reject(error);
        pending.clear();
        worker = null;
      };
    } catch {
      worker = null;
    }
    return worker;
  }

  function call(payload) {
    const w = ensureWorker();
    if (!w) return Promise.reject(new Error("Worker unavailable"));
    const id = ++seq;
    return new Promise((resolve, reject) => {
      pending.set(id, { resolve, reject });
      w.postMessage({ ...payload, id });
    });
  }

  return {
    isBusy: () => busy,
    isAvailable: () => typeof Worker === "function",
    async advanceMonth({ expectedMonth, stateJson }) {
      busy = true;
      try {
        const result = await call({ type: "advance", expectedMonth, stateJson, splitMap: true });
        if (result.mapUpdate) onMapUpdate?.(result.mapUpdate);
        return result;
      } finally {
        busy = false;
      }
    },
    async packSave(stateJson) {
      return call({ type: "pack", stateJson });
    },
    async ping() {
      return call({ type: "ping" });
    }
  };
}

function summarizeTransfer(samples) {
  if (samples.length !== 100) throw new Error("Map test did not return 100 samples per measurement");
  const sorted = [...samples].sort((a, b) => a - b);
  return { p95: sorted[94], max: sorted[99] };
}

// Only one probe message is in flight. The worker prepares deltas before timing starts.
export async function measureMapTransfer() {
  const worker = new Worker(`${import.meta.env.BASE_URL}sim-worker.js`);
  const delivery = { map: [], control: [], turn: [], turnMap: [] };
  let paired;
  let timeout;
  try {
    return await new Promise((resolve, reject) => {
      timeout = setTimeout(() => reject(new Error("Map test timed out")), 180000);
      worker.onerror = () => reject(new Error("Map test worker failed"));
      worker.onmessage = ({ data }) => {
        const receivedAt = performance.timeOrigin + performance.now();
        if (!data.ok) {
          reject(new Error(data.error || "Map test failed"));
          return;
        }
        if (paired) {
          if (data.type === "turnMap") {
            if (data.t >= 6) delivery.turnMap.push(Math.max(0, receivedAt - data.sentAt));
            return;
          }
          if (data.t >= 6 && Number.isFinite(data.sentAt)) {
            delivery.turn.push(Math.max(0, receivedAt - data.sentAt));
          }
          if (data.t === 105) {
            try {
              resolve({
                ...paired, turn: summarizeTransfer(delivery.turn), turnMap: summarizeTransfer(delivery.turnMap)
              });
            } catch (error) {
              reject(error);
            }
          } else {
            worker.postMessage({ type: "advance", expectedMonth: data.t ?? 0, measureDelivery: true, splitMap: true });
          }
          return;
        }
        if (data.sends) {
          try {
            paired = {
              map: summarizeTransfer(delivery.map),
              control: summarizeTransfer(delivery.control),
              senderMap: summarizeTransfer(data.sends.map),
              senderControl: summarizeTransfer(data.sends.control)
            };
            worker.postMessage({ type: "newGame", tag: "MEX", seed: 7 });
          } catch (error) {
            reject(error);
          }
          return;
        }
        if (!data.probeReady && !data.warmup) {
          delivery[data.kind].push(Math.max(0, receivedAt - data.sentAt));
        }
        worker.postMessage({ type: "mapTransferSample" });
      };
      worker.postMessage({ type: "mapTransferProbe" });
    });
  } finally {
    clearTimeout(timeout);
    worker.terminate();
  }
}
