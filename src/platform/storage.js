import { Capacitor } from "@capacitor/core";
import { Filesystem, Directory, Encoding } from "@capacitor/filesystem";

const LEGACY_KEYS = [
  "vic.auto", "vic.autoM", "vic.slot",
  "vic.s1", "vic.s2", "vic.s3",
  "vic.s1m", "vic.s2m", "vic.s3m"
];

function safeKeyToFile(key) {
  return String(key).replace(/[^a-z0-9._-]/gi, "_") + ".json";
}

/**
 * Storage v2:
 * - Native Android (Capacitor): keeps saves in Directory.Data/saves/
 * - Web / PWA: stores in IndexedDB ("vic" / objectStore "s") with persistent storage request
 * - Android imports browser saves once, keeping existing native files.
 * - Web silently imports older localStorage keys into IndexedDB.
 */
export function createStorageAdapter({
  filesystem = Filesystem,
  isNative = () => Capacitor.getPlatform() === "android"
} = {}) {
  const mem = {};
  const nativeVersions = new Map();
  let db = null;
  let initialization;
  let nativeWrites = Promise.resolve();
  let migratedLegacyCount = 0;
  let migrationError = null;

  const openIdb = () =>
    new Promise((resolve, reject) => {
      if (typeof indexedDB === "undefined") return resolve();
      const request = indexedDB.open("vic", 1);
      request.onupgradeneeded = () => request.result.createObjectStore("s");
      request.onsuccess = () => {
        db = request.result;
        resolve();
      };
      request.onerror = () => reject(request.error || new Error("Browser save store unavailable"));
      request.onblocked = () => reject(new Error("Browser save store is blocked"));
    });

  const txIdb = (mode, fn) =>
    new Promise((resolve, reject) => {
      if (!db) return reject(new Error("no store"));
      try {
        const t = db.transaction("s", mode);
        fn(t.objectStore("s"));
        t.oncomplete = () => resolve();
        t.onerror = t.onabort = () => reject(t.error || new Error("write failed"));
      } catch (err) {
        reject(err);
      }
    });

  const nativePath = path => ({ path: `saves/${path}`, directory: Directory.Data });
  const migrationMarker = ".browser-imported";

  async function readNativeDir() {
    await filesystem.mkdir({ path: "saves", directory: Directory.Data, recursive: true }).catch(() => {});
    const list = await filesystem.readdir({ path: "saves", directory: Directory.Data });
    const files = list.files.map(entry => typeof entry === "string" ? entry : entry.name);
    for (const name of files.filter(name => name.endsWith(".json"))) {
      const { data } = await filesystem.readFile({ ...nativePath(name), encoding: Encoding.UTF8 });
      let record;
      try {
        record = JSON.parse(data);
      } catch (error) {
        // A fallback copy may leave an incomplete alternate slot after interruption.
        if (/\.json\.[01]\.json$/.test(name)) continue;
        throw error;
      }
      const { key, val, version = 0 } = record;
      if (typeof key !== "string" || val === undefined || nativeFileName(key, version) !== name) {
        throw new Error("Invalid native save file");
      }
      if (version <= (nativeVersions.get(key) ?? -1)) continue;
      nativeVersions.set(key, version);
      if (val === null) delete mem[key];
      else mem[key] = val;
    }
    return files.includes(migrationMarker);
  }

  async function writeNativeFile(name, data) {
    const temp = `${name}.tmp`;
    await filesystem.writeFile({ ...nativePath(temp), data, encoding: Encoding.UTF8 });
    await filesystem.rename({ from: nativePath(temp).path, to: nativePath(name).path, directory: Directory.Data });
  }

  function nativeFileName(key, version) {
    const base = safeKeyToFile(key);
    return version === 0 ? base : `${base}.${version % 2}.json`;
  }

  async function writeNativeKey(key, val) {
    const version = (nativeVersions.get(key) ?? 0) + 1;
    // The plugin may delete an existing target before rename. Keep the previous version in the other slot.
    await writeNativeFile(nativeFileName(key, version), JSON.stringify({ key, val, version }));
    nativeVersions.set(key, version);
  }

  function enqueueNativeWrite(write) {
    const operation = nativeWrites.then(init).then(write);
    nativeWrites = operation.catch(() => {});
    return operation;
  }

  async function migrateNativeBrowserSaves() {
    const browserSaves = {};
    // Browser storage may be disabled in the WebView. Native saving must still work.
    try {
      await openIdb();
      if (db) await readBrowserSaves(browserSaves);
    } catch (error) {
      migrationError = error;
    }
    try {
      for (const key of LEGACY_KEYS) {
        if (browserSaves[key] === undefined) {
          const value = globalThis.localStorage?.getItem(key);
          if (value != null) browserSaves[key] = value;
        }
      }
    } catch (error) {
      migrationError ??= error;
    }
    for (const key of LEGACY_KEYS) {
      if (nativeVersions.has(key) || browserSaves[key] === undefined) continue;
      await writeNativeKey(key, browserSaves[key]);
      mem[key] = browserSaves[key];
      migratedLegacyCount++;
    }
    if (!migrationError) await writeNativeFile(migrationMarker, "1");
  }

  function readBrowserSaves(target) {
    return new Promise((resolve, reject) => {
      const transaction = db.transaction("s");
      const request = transaction.objectStore("s").openCursor();
      request.onsuccess = () => {
        const cursor = request.result;
        if (!cursor) return;
        target[cursor.key] = cursor.value;
        cursor.continue();
      };
      transaction.oncomplete = () => resolve();
      transaction.onabort = () => reject(transaction.error || new Error("read failed"));
    });
  }

  async function migrateLegacyLocalStorage() {
    try {
      if (typeof localStorage === "undefined") return;
      const found = {};
      for (const k of LEGACY_KEYS) {
        const v = localStorage.getItem(k);
        if (v != null) found[k] = v;
      }
      const keys = Object.keys(found);
      if (!keys.length) return;
      for (const k of keys) {
        if (mem[k] === undefined) {
          mem[k] = found[k];
          migratedLegacyCount++;
          if (db) {
            await txIdb("readwrite", s => s.put(found[k], k)).catch(() => {});
          }
        }
        localStorage.removeItem(k);
      }
    } catch {
      // Safe no-op in sandboxed storage
    }
  }

  async function initialize() {
    if (isNative()) {
      if (await readNativeDir()) return;
      await migrateNativeBrowserSaves().catch(error => { migrationError ??= error; });
      return;
    }
    await openIdb().catch(() => {});
    if (db) await readBrowserSaves(mem).catch(() => {});
    try {
      if (typeof navigator !== "undefined" && navigator.storage?.persist) {
        navigator.storage.persist().catch(() => {});
      }
    } catch {
      // Ignore permission unavailability
    }
    await migrateLegacyLocalStorage();
  }

  function init() {
    initialization ??= initialize().catch(error => {
      initialization = undefined;
      throw error;
    });
    return initialization;
  }

  return {
    m: mem,
    init,
    get(k) {
      return mem[k] === undefined ? null : mem[k];
    },
    async set(k, v) {
      if (isNative()) {
        return enqueueNativeWrite(async () => {
          await writeNativeKey(k, v);
          mem[k] = v;
        });
      }
      if (db) await txIdb("readwrite", s => s.put(v, k));
      mem[k] = v;
    },
    async del(k) {
      if (isNative()) {
        return enqueueNativeWrite(async () => {
          if (mem[k] === undefined) return;
          await writeNativeKey(k, null);
          delete mem[k];
        });
      }
      if (db) await txIdb("readwrite", s => s.delete(k)).catch(() => {});
      delete mem[k];
    },
    async exportFile(name, text) {
      await filesystem.writeFile({
        path: name, data: text, directory: Directory.Documents, encoding: Encoding.UTF8, recursive: true
      });
    },
    stats() {
      return {
        migrationError,
        native: isNative(),
        hasIdb: !!db,
        migratedLegacyCount,
        keys: Object.keys(mem)
      };
    }
  };
}
