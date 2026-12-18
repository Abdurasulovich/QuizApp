// Local storage in the browser (IndexedDB): downloaded subjects and the user's test results.
// Data stays on the user's own device, like the SQLite database in the mobile app.

const DB_NAME = "quiz-web";
const DB_VERSION = 1;

let dbPromise = null;

function openDb() {
  dbPromise ??= new Promise((resolve, reject) => {
    if (!("indexedDB" in window)) {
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
    req.onsuccess = () => resolve(req.result);
    req.onerror = () => reject(req.error);
    req.onblocked = () => reject(new Error("Ma'lumotlar bazasi band. Boshqa oynalarni yoping."));
  });
  return dbPromise;
}

function wrap(req) {
  return new Promise((resolve, reject) => {
    req.onsuccess = () => resolve(req.result);
    req.onerror = () => reject(req.error);
  });
}

async function run(storeNames, mode, work) {
  const db = await openDb();
  const tx = db.transaction(storeNames, mode);
  const done = new Promise((resolve, reject) => {
    tx.oncomplete = resolve;
    tx.onerror = () => reject(tx.error);
    tx.onabort = () => reject(tx.error ?? new Error("Saqlab bo'lmadi"));
  });
  const stores = Object.fromEntries([].concat(storeNames).map((n) => [n, tx.objectStore(n)]));
  const result = await work(stores);
  await done;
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
