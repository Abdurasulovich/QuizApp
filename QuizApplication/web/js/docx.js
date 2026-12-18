// Reads questions from a .docx file. Same format as the mobile app (Data/DocxQuizParser.cs):
//   +++++  separates questions
//   =====  separates the question text and its options
//   #      at the start of an option marks the correct answer

const QUESTION_SEPARATOR = "+++++";
const OPTION_SEPARATOR = "=====";
const CORRECT_MARKER = "#";
const W_NS = "http://schemas.openxmlformats.org/wordprocessingml/2006/main";

/** @returns {Promise<{text:string, options:{text:string, correct:boolean}[]}[]>} */
export async function parseDocx(arrayBuffer) {
  const xmlBytes = await readZipEntry(arrayBuffer, "word/document.xml");
  if (!xmlBytes) throw new Error("word/document.xml topilmadi");

  const xml = new TextDecoder("utf-8").decode(xmlBytes);
  const doc = new DOMParser().parseFromString(xml, "application/xml");
  if (doc.getElementsByTagName("parsererror").length > 0) throw new Error("XML xato");

  const body = doc.getElementsByTagNameNS(W_NS, "body")[0];
  if (!body) return [];

  const parts = [];
  for (const p of body.getElementsByTagNameNS(W_NS, "p")) {
    for (const t of p.getElementsByTagNameNS(W_NS, "t")) parts.push(t.textContent);
    parts.push("\n");
  }
  return parseText(parts.join(""));
}

export function parseText(fullText) {
  const result = [];

  for (const rawBlock of fullText.split(QUESTION_SEPARATOR)) {
    const block = rawBlock.trim();
    if (!block) continue;

    const parts = block.split(OPTION_SEPARATOR);
    if (parts.length < 2) continue;

    const text = parts[0].trim();
    if (!text) continue;

    const options = [];
    for (let i = 1; i < parts.length; i++) {
      let opt = parts[i].trim();
      if (!opt) continue;

      const correct = opt.startsWith(CORRECT_MARKER);
      if (correct) opt = opt.substring(CORRECT_MARKER.length).trim();
      if (!opt) continue;

      options.push({ text: opt, correct });
    }

    if (options.length < 2) continue;
    if (!options.some((o) => o.correct)) continue;

    result.push({ text, options });
  }

  return result;
}

// --- Minimal ZIP reader (a .docx is a ZIP archive) ---------------------------------

async function readZipEntry(buffer, wantedName) {
  const bytes = new Uint8Array(buffer);
  const view = new DataView(buffer);

  // End of central directory record: last 22..65557 bytes.
  let eocd = -1;
  for (let i = bytes.length - 22; i >= Math.max(0, bytes.length - 65557); i--) {
    if (view.getUint32(i, true) === 0x06054b50) { eocd = i; break; }
  }
  if (eocd < 0) throw new Error("fayl .docx emas");

  const entryCount = view.getUint16(eocd + 10, true);
  let ptr = view.getUint32(eocd + 16, true);
  const decoder = new TextDecoder();

  for (let n = 0; n < entryCount; n++) {
    if (view.getUint32(ptr, true) !== 0x02014b50) throw new Error("ZIP buzilgan");

    const method = view.getUint16(ptr + 10, true);
    const compressedSize = view.getUint32(ptr + 20, true);
    const nameLen = view.getUint16(ptr + 28, true);
    const extraLen = view.getUint16(ptr + 30, true);
    const commentLen = view.getUint16(ptr + 32, true);
    const localOffset = view.getUint32(ptr + 42, true);
    const name = decoder.decode(bytes.subarray(ptr + 46, ptr + 46 + nameLen));

    if (name === wantedName) {
      const localNameLen = view.getUint16(localOffset + 26, true);
      const localExtraLen = view.getUint16(localOffset + 28, true);
      const start = localOffset + 30 + localNameLen + localExtraLen;
      const data = bytes.subarray(start, start + compressedSize);
      if (method === 0) return data;
      if (method === 8) return inflateRaw(data);
      throw new Error(`ZIP siqish usuli qo'llab-quvvatlanmaydi (${method})`);
    }

    ptr += 46 + nameLen + extraLen + commentLen;
  }
  return null;
}

async function inflateRaw(data) {
  if (typeof DecompressionStream === "undefined") {
    throw new Error("brauzeringiz eskirgan, uni yangilang");
  }
  const stream = new Blob([data]).stream().pipeThrough(new DecompressionStream("deflate-raw"));
  return new Uint8Array(await new Response(stream).arrayBuffer());
}
