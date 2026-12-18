// Local storage in the browser (IndexedDB): downloaded subjects and the user's test results.
// Data stays on the user's own device, like the SQLite database in the mobile app.

const DB_NAME = "quiz-web";
const DB_VERSION = 1;

let dbPromise = null;   // the open connection (opened again whenever the browser closes it)
let currentDb = null;
let everOpened = false; // IndexedDB has worked at least once in this page
let memory = null;      // fallback stores when the browser does not allow IndexedDB at all

function openDb() {
  dbPromise ??= new Promise((resolve, reject) => {
    if (!("indexedDB" in window) || !indexedDB) {
      reject(new Error("Brauzeringiz ma'lumot saqlashni qo'llab-quvvatlamaydi."));
      return;
    }
    const req = indexedDB.open(DB_NAME, DB_VERSION);
    req.onupgradeneeded = () => {
      const db = req.result;
      // { id (Drive file id), title, version, questionCount, syncedAt }
      db.createObjectStore("subjects", { keyPath: "id" });
      // { id (Drive file id), questions: [{ text, options: [{ text, correct }] }] }
      db.createObjectStore("questions", { keyPath: "id" });
      // { id, subjectId, subjectTitle, total, correct, wrong, unanswered,
      //   percentage, shuffled, startedAt, finishedAt }  (times in ms)
      db.createObjectStore("results", { keyPath: "id", autoIncrement: true });
    };
    req.onsuccess = () => {
      const db = req.result;
      // Safari closes the connection by itself at times (app switch, low memory,
      // in-app browsers). Forget it then, so the next call opens a new one.
      db.onclose = () => forgetConnection(db);
      db.onversionchange = () => forgetConnection(db);
      currentDb = db;
      everOpened = true;
      resolve(db);
    };
    req.onerror = () => reject(req.error);
    req.onblocked = () => reject(new Error("Ma'lumotlar bazasi band. Boshqa oynalarni yoping."));
  });
  return dbPromise;
}

/** Drop a connection (default: the current one) so the next call opens a new one. */
function forgetConnection(db = currentDb) {
  if (db) {
    try { db.close(); } catch { /* already closed */ }
  }
  // A late "close" event from an older connection must not drop the current one.
  if (db === currentDb) {
    currentDb = null;
    dbPromise = null;
  }
}

function wrap(req) {
  return new Promise((resolve, reject) => {
    req.onsuccess = () => resolve(req.result);
    req.onerror = () => reject(req.error);
  });
}

async function runOnce(storeNames, mode, work) {
  const db = await openDb();
  const tx = db.transaction(storeNames, mode); // throws if the connection is closing
  const done = new Promise((resolve, reject) => {
    tx.oncomplete = resolve;
    tx.onerror = () => reject(tx.error);
    tx.onabort = () => reject(tx.error ?? new Error("Saqlab bo'lmadi"));
  });
  done.catch(() => {}); // handled below; avoids an "unhandled rejection" if work() throws first
  const stores = Object.fromEntries([].concat(storeNames).map((n) => [n, tx.objectStore(n)]));
  const result = await work(stores);
  await done;
  return result;
}

async function run(storeNames, mode, work) {
  if (memory) return runInMemory(storeNames, work);

  let lastError;
  for (let attempt = 1; attempt <= 3; attempt++) {
    try {
      return await runOnce(storeNames, mode, work);
    } catch (e) {
      // A failed transaction commits nothing, so trying again on a new connection is safe.
      lastError = e;
      forgetConnection();
      await new Promise((r) => setTimeout(r, 150 * attempt));
    }
  }

  // IndexedDB never worked in this browser (e.g. blocked in private mode):
  // keep going with temporary storage instead of stopping the app.
  if (!everOpened) {
    memory = createMemoryStores();
    return runInMemory(storeNames, work);
  }
  throw lastError;
}

/** True when the browser refused to store data: results are lost when the page closes. */
export const isTemporary = () => memory !== null;

// --- Temporary in-memory fallback (same calls as an IDBObjectStore) -----------------

function createMemoryStores() {
  const store = (autoIncrement) => {
    const rows = new Map();
    let nextId = 1;
    const request = (fn) => {
      const req = { result: undefined, error: null, onsuccess: null, onerror: null };
      setTimeout(() => {
        try { req.result = fn(); req.onsuccess?.(); } catch (e) { req.error = e; req.onerror?.(); }
      });
      return req;
    };
    return {
      get: (id) => request(() => structuredClone(rows.get(id))),
      getAll: () => request(() => [...rows.values()].map((r) => structuredClone(r))),
      put: (v) => request(() => { rows.set(v.id, structuredClone(v)); return v.id; }),
      add: (v) => request(() => {
        const id = autoIncrement ? nextId++ : v.id;
        rows.set(id, { ...structuredClone(v), id });
        return id;
      }),
      delete: (id) => request(() => { rows.delete(id); }),
      clear: () => request(() => { rows.clear(); }),
    };
  };
  return { subjects: store(false), questions: store(false), results: store(true) };
}

async function runInMemory(storeNames, work) {
  const stores = Object.fromEntries([].concat(storeNames).map((n) => [n, memory[n]]));
  const result = await work(stores);
  await new Promise((r) => setTimeout(r)); // let queued writes finish, like a committed transaction
  return result;
}

/** Ask the browser not to clear our data (helps on iPhone/Safari). */
export function requestPersistence() {
  navigator.storage?.persist?.().catch(() => {});
}

// --- Subjects -----------------------------------------------------------------------

export async function getSubjects() {
  const list = await run("subjects", "readonly", (s) => wrap(s.subjects.getAll()));
  return list.sort((a, b) => a.title.localeCompare(b.title, "uz"));
}

export function getSubject(id) {
  return run("subjects", "readonly", (s) => wrap(s.subjects.get(id)));
}

export async function getQuestions(id) {
  const row = await run("questions", "readonly", (s) => wrap(s.questions.get(id)));
  return row?.questions ?? [];
}

export function saveSubject(subject, questions) {
  return run(["subjects", "questions"], "readwrite", async (s) => {
    s.subjects.put(subject);
    s.questions.put({ id: subject.id, questions });
  });
}

export function deleteSubject(id) {
  return run(["subjects", "questions"], "readwrite", async (s) => {
    s.subjects.delete(id);
    s.questions.delete(id);
  });
}

// --- Results ------------------------------------------------------------------------

export async function saveResult(result) {
  const id = await run("results", "readwrite", (s) => wrap(s.results.add(result)));
  return { ...result, id };
}

export function getResult(id) {
  return run("results", "readonly", (s) => wrap(s.results.get(id)));
}

/** Newest first. */
export async function getAllResults() {
  const list = await run("results", "readonly", (s) => wrap(s.results.getAll()));
  return list.sort((a, b) => b.finishedAt - a.finishedAt);
}

/** subjectId → newest result. */
export async function getLatestBySubject() {
  const map = new Map();
  for (const r of await getAllResults()) {
    if (!map.has(r.subjectId)) map.set(r.subjectId, r);
  }
  return map;
}

export function deleteAllResults() {
  return run("results", "readwrite", (s) => wrap(s.results.clear()));
}
