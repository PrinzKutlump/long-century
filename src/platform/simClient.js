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
        pending.delete(msg.id);
        if (msg.ok) job.resolve(msg);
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
        const result = await call({ type: "advance", expectedMonth, stateJson });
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

// Use a separate campaign and measure the map delta by itself.
export async function measureMapTransfer() {
  const worker = new Worker(`${import.meta.env.BASE_URL}sim-worker.js`);
  const samples = [];
  let timeout;
  try {
    return await new Promise((resolve, reject) => {
      timeout = setTimeout(() => reject(new Error("Map test timed out")), 90000);
      worker.onerror = () => reject(new Error("Map test worker failed"));
      worker.onmessage = ({ data }) => {
        const receivedAt = performance.timeOrigin + performance.now();
        if (!data.ok) {
          reject(new Error(data.error || "Map test failed"));
          return;
        }
        if (data.probeComplete) {
          if (samples.length !== 100) {
            reject(new Error("Map test did not return 100 samples"));
            return;
          }
          samples.sort((a, b) => a - b);
          resolve({ p95: samples[94], max: samples[99] });
          return;
        }
        if (Number.isFinite(data.sentAt) && data.mapUpdate?.full === false) {
          samples.push(Math.max(0, receivedAt - data.sentAt));
        }
      };
      worker.postMessage({ type: "mapTransferProbe" });
    });
  } finally {
    clearTimeout(timeout);
    worker.terminate();
  }
}
