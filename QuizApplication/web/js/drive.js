// Reads the public Google Drive folder with the Drive v3 REST API and an API key
// (same as Services/GoogleDriveService.cs in the mobile app).
import { DRIVE_API_KEY, DRIVE_FOLDER_ID } from "./config.js";

const API_BASE = "https://www.googleapis.com/drive/v3/files";
const DOCX_MIME = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
const GOOGLE_DOC_MIME = "application/vnd.google-apps.document";

export class DriveError extends Error {}

export function isConfigured() {
  return !DRIVE_FOLDER_ID.startsWith("PUT_") && !DRIVE_API_KEY.startsWith("PUT_");
}

/** @returns {Promise<{id:string, name:string, mimeType:string, version:string}[]>} */
export async function listTestFiles() {
  if (!isConfigured()) throw new DriveError("Google Drive sozlanmagan (web/js/config.js).");

  const q =
    `'${DRIVE_FOLDER_ID}' in parents and trashed = false and ` +
    `(mimeType = '${DOCX_MIME}' or mimeType = '${GOOGLE_DOC_MIME}')`;

  const files = [];
  let pageToken = null;
  do {
    const params = new URLSearchParams({
      q,
      fields: "nextPageToken,files(id,name,mimeType,modifiedTime,md5Checksum)",
      pageSize: "1000",
      supportsAllDrives: "true",
      includeItemsFromAllDrives: "true",
      key: DRIVE_API_KEY,
    });
    if (pageToken) params.set("pageToken", pageToken);

    const response = await request(`${API_BASE}?${params}`);
    const json = await response.json();
    for (const f of json.files ?? []) {
      if (!f.id) continue;
      files.push({
        id: f.id,
        name: f.name ?? "",
        mimeType: f.mimeType ?? "",
        version: f.md5Checksum ?? f.modifiedTime ?? "",
      });
    }
    pageToken = json.nextPageToken ?? null;
  } while (pageToken);

  return files;
}

/** @returns {Promise<ArrayBuffer>} */
export async function downloadDocx(file) {
  const id = encodeURIComponent(file.id);
  const url = file.mimeType === GOOGLE_DOC_MIME
    ? `${API_BASE}/${id}/export?mimeType=${encodeURIComponent(DOCX_MIME)}&key=${DRIVE_API_KEY}`
    : `${API_BASE}/${id}?alt=media&supportsAllDrives=true&key=${DRIVE_API_KEY}`;
  const response = await request(url);
  return response.arrayBuffer();
}

async function request(url) {
  let response;
  try {
    response = await fetch(url, { cache: "no-store" });
  } catch {
    throw new DriveError("Internetga ulanib bo'lmadi.");
  }
  if (response.ok) return response;

  let detail = "";
  try {
    detail = (await response.json())?.error?.message ?? "";
  } catch {
    // Not JSON; use the status code only.
  }

  const hint =
    response.status === 404 ? "Papka yoki fayl topilmadi. Papka \"Anyone with the link\" qilib ulashilganini tekshiring." :
    response.status === 403 ? "Ruxsat yo'q. API kalit va papka ulashilganini tekshiring." :
    response.status === 400 ? "So'rov noto'g'ri (API kalit yoki papka ID xato bo'lishi mumkin)." :
    `Google Drive xatosi (${response.status}).`;

  throw new DriveError(detail ? `${hint}\n${detail}` : hint);
}
