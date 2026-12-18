// Keeps the local copy of the tests in step with the Google Drive folder
// (same logic as Services/SubjectSyncService.cs in the mobile app).
import { DriveError, downloadDocx, listTestFiles } from "./drive.js";
import { parseDocx } from "./docx.js";
import * as db from "./db.js";

/** Result of the last sync: { success, added, updated, removed, warnings: string[], error } */
export let lastResult = null;

let running = null;

/** @param {(p:{stage:string, current:number, total:number}) => void} [onProgress] */
export function sync(onProgress) {
  running ??= doSync(onProgress ?? (() => {})).finally(() => { running = null; });
  return running;
}

async function doSync(progress) {
  progress({ stage: "Testlar ro'yxati olinmoqda...", current: 0, total: 1 });

  let files;
  try {
    files = await listTestFiles();
  } catch (e) {
    return (lastResult = failed(e instanceof DriveError ? e.message : "Internetga ulanib bo'lmadi."));
  }

  const local = new Map((await db.getSubjects()).map((s) => [s.id, s]));
  const warnings = [];
  let added = 0, updated = 0, removed = 0;

  // 1. Subjects whose file was removed from the folder.
  const remoteIds = new Set(files.map((f) => f.id));
  for (const s of local.values()) {
    if (!remoteIds.has(s.id)) {
      await db.deleteSubject(s.id);
      local.delete(s.id);
      removed++;
    }
  }

  // 2. New or changed files.
  const toDownload = files.filter((f) => {
    const s = local.get(f.id);
    return !s || s.version !== f.version || s.title !== titleFromFileName(f.name);
  });

  for (let i = 0; i < toDownload.length; i++) {
    const file = toDownload[i];
    const title = titleFromFileName(file.name);
    progress({ stage: `Yuklanmoqda: ${title}`, current: i, total: toDownload.length });

    let questions;
    try {
      const bytes = await downloadDocx(file);
      questions = await parseDocx(bytes);
    } catch (e) {
      warnings.push(e instanceof DriveError
        ? `${title}: yuklab bo'lmadi (internet).`
        : `${title}: fayl o'qilmadi (${e.message}).`);
      continue;
    }

    if (questions.length === 0) {
      warnings.push(`${title}: savollar topilmadi (+++++ / ===== / # formatini tekshiring).`);
      continue;
    }

    const isNew = !local.has(file.id);
    const subject = {
      id: file.id,
      title,
      version: file.version,
      questionCount: questions.length,
      syncedAt: Date.now(),
    };
    await db.saveSubject(subject, questions);
    local.set(file.id, subject);
    if (isNew) added++; else updated++;
  }

  progress({ stage: "Tayyor", current: toDownload.length, total: Math.max(1, toDownload.length) });
  return (lastResult = { success: true, added, updated, removed, warnings, error: null });
}

function failed(error) {
  return { success: false, added: 0, updated: 0, removed: 0, warnings: [], error };
}

/** "Tadqiqot_usullari.docx" → "Tadqiqot usullari". */
export function titleFromFileName(fileName) {
  let name = fileName.toLowerCase().endsWith(".docx") ? fileName.slice(0, -5) : fileName;
  name = name.replaceAll("_", " ").trim();
  return name || fileName;
}
