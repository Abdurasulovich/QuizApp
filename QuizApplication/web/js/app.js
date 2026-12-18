// Quiz web app: the same screens and flow as the mobile app.
//   #/            startup (download tests from Google Drive)
//   #/home        subject list
//   #/setup/<id>  question count (optional) + shuffle
//   #/quiz        the test
//   #/result/<n>  one result
//   #/history     all results
import * as db from "./db.js";
import { lastResult, sync } from "./sync.js";

const app = document.getElementById("app");
const QUIZ_STATE_KEY = "quiz-state";
const PRESETS = [10, 20, 30, 50, 100];

let started = false;     // startup sync finished
let renderToken = 0;     // drops stale async renders
let renderedRoute = "";  // route currently on screen
let quiz = null;         // the running test, see startQuiz()

// --- Helpers ------------------------------------------------------------------------

const esc = (value) => String(value ?? "").replace(/[&<>"']/g, (c) =>
  ({ "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;" })[c]);

const pad = (n) => String(n).padStart(2, "0");

function formatDay(ms) {
  const d = new Date(ms);
  return `${pad(d.getDate())}.${pad(d.getMonth() + 1)}.${d.getFullYear()}`;
}

function formatDateTime(ms) {
  const d = new Date(ms);
  return `${formatDay(ms)} ${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

function formatDuration(ms) {
  const total = Math.max(0, Math.floor(ms / 1000));
  const h = Math.floor(total / 3600);
  const m = Math.floor((total % 3600) / 60);
  const s = total % 60;
  return h >= 1 ? `${h} soat ${m} daq` : `${m} daq ${s} son`;
}

/** Colour for a score in lists (same thresholds as the app). */
const scoreClass = (p) => (p >= 70 ? "good" : p >= 50 ? "ok" : "bad");

function shuffled(list) {
  const a = list.slice();
  for (let i = a.length - 1; i > 0; i--) {
    const j = Math.floor(Math.random() * (i + 1));
    [a[i], a[j]] = [a[j], a[i]];
  }
  return a;
}

const delay = (ms) => new Promise((r) => setTimeout(r, ms));

const ICON_BACK = `<svg viewBox="0 0 24 24" width="28" height="28" aria-hidden="true"><path d="M15 5l-7 7 7 7" fill="none" stroke="currentColor" stroke-width="2.4" stroke-linecap="round" stroke-linejoin="round"/></svg>`;
const ICON_REFRESH = `<svg viewBox="0 0 24 24" width="20" height="20" aria-hidden="true"><path d="M20 12a8 8 0 1 1-2.34-5.66M20 4v5h-5" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"/></svg>`;
const CHEVRON = `<svg viewBox="0 0 24 24" width="22" height="22" aria-hidden="true"><path d="M9 5l7 7-7 7" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"/></svg>`;

// --- Dialog (like DisplayAlert) -----------------------------------------------------

function dialog({ title, message, ok, cancel = null, danger = false }) {
  return new Promise((resolve) => {
    const el = document.createElement("div");
    el.className = "dialog-backdrop";
    el.innerHTML = `
      <div class="dialog" role="alertdialog" aria-modal="true" aria-labelledby="dlg-title" aria-describedby="dlg-msg">
        <h2 id="dlg-title">${esc(title)}</h2>
        <p id="dlg-msg">${esc(message)}</p>
        <div class="dialog-actions">
          ${cancel ? `<button class="dlg-btn" data-v="0">${esc(cancel)}</button>` : ""}
          <button class="dlg-btn dlg-ok ${danger ? "danger" : ""}" data-v="1">${esc(ok)}</button>
        </div>
      </div>`;

    const close = (value) => {
      document.removeEventListener("keydown", onKey, true);
      el.remove();
      resolve(value);
    };
    const onKey = (e) => {
      if (e.key === "Escape") { e.preventDefault(); e.stopPropagation(); close(false); }
    };
    el.addEventListener("click", (e) => {
      const btn = e.target.closest("[data-v]");
      if (btn) close(btn.dataset.v === "1");
      else if (e.target === el && cancel) close(false);
    });
    document.addEventListener("keydown", onKey, true);
    document.body.appendChild(el);
    el.querySelector(".dlg-ok").focus();
  });
}

const dialogOpen = () => document.querySelector(".dialog-backdrop") !== null;

// --- Routing ------------------------------------------------------------------------

const currentPath = () => decodeURI(location.hash.replace(/^#/, "")) || "/";

function go(path, { replace = false } = {}) {
  const url = "#" + encodeURI(path);
  if (replace) history.replaceState(null, "", url);
  else history.pushState(null, "", url);
  render();
}

window.addEventListener("popstate", () => {
  // Browser/phone Back during a test: stay on the test and ask, like the app's Back button.
  if (quiz && !quiz.finished && currentPath() !== "/quiz") {
    history.forward();
    setTimeout(() => {
      if (currentPath() !== "/quiz") history.replaceState(null, "", "#/quiz");
    }, 300);
    askFinish();
    return;
  }
  if (currentPath() === "/quiz" && renderedRoute === "quiz" && quiz) return;
  render();
});

function render() {
  const token = ++renderToken;
  if (!started) return renderStartup();

  const [, route = "", param = ""] = currentPath().split("/");
  switch (route) {
    case "home": return renderHome(token);
    case "setup": return renderSetup(token, param);
    case "quiz": return renderQuiz();
    case "result": return renderResult(token, Number(param));
    case "history": return renderHistory(token);
    default: return go("/home", { replace: true });
  }
}

function show(route, html, { wide = false, alt = false } = {}) {
  renderedRoute = route;
  document.body.classList.toggle("alt-bg", alt);
  app.innerHTML = `<div class="screen ${wide ? "wide" : ""}">${html}</div>`;
}

// --- Startup ------------------------------------------------------------------------

function renderStartup() {
  if (renderedRoute === "startup") return;
  show("startup", `
    <div class="startup">
      <h1 class="startup-title">Testlar yuklanmoqda</h1>
      <p class="muted center" id="stage">Tayyorlanmoqda...</p>
      <div class="progress" id="progress"><div class="progress-fill" id="progress-fill"></div></div>
      <div class="spinner" id="spinner" role="status" aria-label="Yuklanmoqda"></div>
      <div class="startup-error" id="error" hidden>
        <div class="error-box" id="error-text"></div>
        <button class="btn btn-primary" id="retry">Qayta urinish</button>
      </div>
    </div>`);
  app.querySelector("#retry").onclick = runStartup;
  runStartup();
}

async function runStartup() {
  // Keep references: once the app opens, these elements are no longer on the page.
  const [stage, fill, bar, spinner, errorBox, errorText] =
    ["#stage", "#progress-fill", "#progress", "#spinner", "#error", "#error-text"]
      .map((sel) => app.querySelector(sel));
  const setBusy = (busy) => {
    bar.hidden = !busy;
    spinner.hidden = !busy;
  };
  const showError = (message, stageText) => {
    stage.textContent = stageText;
    errorText.textContent = message;
    errorBox.hidden = false;
  };

  errorBox.hidden = true;
  stage.textContent = "Tayyorlanmoqda...";
  fill.style.width = "0%";
  setBusy(true);

  try {
    const result = await sync((p) => {
      stage.textContent = p.total > 1 ? `${p.stage} (${p.current + 1}/${p.total})` : p.stage;
      fill.style.width = `${p.total === 0 ? 0 : (p.current / p.total) * 100}%`;
    });
    const hasSubjects = (await db.getSubjects()).length > 0;

    // Offline but tests were downloaded before: go on with the saved copy.
    if (result.success || hasSubjects) {
      started = true;
      enterApp();
      return;
    }
    showError(result.error ?? "Testlarni yuklab bo'lmadi.", "Testlar yuklanmadi");
  } catch (e) {
    showError(e?.message ?? String(e), "Xatolik");
  } finally {
    setBusy(false);
  }
}

/** After startup: open the page from the address (e.g. after a reload), else home. */
function enterApp() {
  const path = currentPath();
  if (path === "/quiz" && restoreQuiz()) return go("/quiz", { replace: true });

  if (/^\/(setup\/.+|result\/\d+|history)$/.test(path)) {
    history.replaceState(null, "", "#/home");
    return go(path); // Back then returns home.
  }
  go("/home", { replace: true });
}

// --- Home: subject list -------------------------------------------------------------

function describeSync(r) {
  const lines = [];
  if (db.isTemporary()) {
    lines.push("Bu brauzer ma'lumot saqlashga ruxsat bermadi: natijalar sahifa yopilganda o'chadi. " +
      "Safari'da oching (shaxsiy rejimda emas) yoki \"Ekranga qo'shish\" qiling.");
  }
  if (r && !r.success) lines.push(`Internet yo'q yoki Drive xatosi — saqlangan testlar ko'rsatilmoqda.\n${r.error}`);
  else if (r?.warnings.length > 0) lines.push(...r.warnings);
  return lines.length > 0 ? lines.join("\n") : null;
}

async function renderHome(token) {
  const [subjects, latest] = await Promise.all([db.getSubjects(), db.getLatestBySubject()]);
  if (token !== renderToken) return;

  const status = describeSync(lastResult);
  const cards = subjects.map((s) => {
    const last = latest.get(s.id);
    const lastText = last
      ? `Oxirgi natija: ${Math.round(last.percentage)}% · ${formatDay(last.finishedAt)}`
      : "Hali topshirilmagan";
    return `
      <button class="card subject-card" data-id="${esc(s.id)}">
        <span class="subject-text">
          <span class="card-title">${esc(s.title)}</span>
          <span class="card-sub">${s.questionCount} ta savol</span>
          <span class="card-sub ${last ? scoreClass(last.percentage) : "muted"}">${esc(lastText)}</span>
        </span>
        <span class="chevron">${CHEVRON}</span>
      </button>`;
  }).join("");

  show("home", `
    <header class="top">
      <h1 class="title-lg">Fanni tanlang</h1>
      <div class="top-actions">
        <button class="icon-btn" id="refresh" title="Yangilash" aria-label="Yangilash">${ICON_REFRESH}</button>
        <button class="pill-btn" id="open-history">Natijalar</button>
      </div>
    </header>
    <p class="hint">Yangi testlarni olish uchun ↻ tugmasini bosing</p>
    ${status ? `<div class="banner">${esc(status)}</div>` : ""}
    <main class="scroll">
      ${subjects.length > 0
        ? `<div class="subject-grid">${cards}</div>`
        : `<div class="empty">
             <p class="empty-title">Fanlar topilmadi</p>
             <p class="muted">Google Drive papkasiga .docx fayl qo'shing va ↻ tugmasini bosing.</p>
           </div>`}
    </main>`, { wide: true });

  app.querySelector("#open-history").onclick = () => go("/history");
  app.querySelectorAll(".subject-card").forEach((el) => {
    el.onclick = () => go(`/setup/${el.dataset.id}`);
  });

  const refresh = app.querySelector("#refresh");
  refresh.onclick = async () => {
    if (refresh.classList.contains("spinning")) return;
    refresh.classList.add("spinning");
    try {
      await sync();
    } finally {
      if (renderedRoute === "home") render();
    }
  };
}

// --- Setup: question count + shuffle ------------------------------------------------

async function renderSetup(token, subjectId) {
  const subject = await db.getSubject(subjectId);
  if (token !== renderToken) return;
  if (!subject) return go("/home", { replace: true });

  const total = subject.questionCount;
  const presets = PRESETS.filter((v) => v < total).map((v) => ({ label: String(v), value: v }));
  presets.push({ label: "Hammasi", value: null });

  show("setup", `
    <header class="top top-back">
      <button class="back-btn" id="back" aria-label="Orqaga">${ICON_BACK}</button>
      <h1 class="title-sm">Testni sozlash</h1>
    </header>
    <main class="scroll pad">
      <div class="setup-head">
        <h2 class="title-xl">${esc(subject.title)}</h2>
        <p class="muted">Bu fanda ${total} ta savol bor</p>
      </div>

      <section class="panel">
        <label class="panel-title" for="count">Nechta savol? (ixtiyoriy)</label>
        <p class="muted small">Bo'sh qoldirsangiz, barcha savollar beriladi. Kamroq tanlasangiz, savollar tasodifiy tanlanadi.</p>
        <input class="input" id="count" type="text" inputmode="numeric" pattern="[0-9]*"
               autocomplete="off" placeholder="Hammasi (${total})">
        <div class="chips">
          ${presets.map((p) => `<button class="chip" data-value="${p.value ?? ""}">${p.label}</button>`).join("")}
        </div>
        <p class="validation" id="validation" hidden></p>
      </section>

      <label class="panel panel-row" for="shuffle">
        <span>
          <span class="row-title">Savollarni aralashtirish</span>
          <span class="muted xsmall">O'chirilsa, fayldagi tartibda beriladi</span>
        </span>
        <span class="switch">
          <input type="checkbox" id="shuffle" role="switch" checked>
          <span class="switch-track"></span>
        </span>
      </label>
    </main>
    <footer class="bottom">
      <button class="btn btn-primary btn-lg" id="start">Testni boshlash</button>
    </footer>`);

  const input = app.querySelector("#count");
  const validation = app.querySelector("#validation");
  const chips = [...app.querySelectorAll(".chip")];

  const syncChips = () => {
    const text = input.value.trim();
    const n = /^\d+$/.test(text) ? Number(text) : null;
    chips.forEach((c) => {
      const v = c.dataset.value;
      c.classList.toggle("selected", v === "" ? text === "" : Number(v) === n);
    });
  };
  syncChips();

  input.oninput = () => { validation.hidden = true; syncChips(); };
  chips.forEach((c) => {
    c.onclick = () => { input.value = c.dataset.value; input.oninput(); };
  });

  app.querySelector("#back").onclick = () => history.back();

  const start = async () => {
    const text = input.value.trim();
    let count = total;
    if (text.length > 0) {
      count = /^\d+$/.test(text) ? Number(text) : 0;
      if (count < 1) {
        validation.textContent = "1 dan katta butun son kiriting yoki bo'sh qoldiring.";
        validation.hidden = false;
        return;
      }
      count = Math.min(count, total);
    }
    if (total === 0) {
      validation.textContent = "Bu fanda savollar yo'q.";
      validation.hidden = false;
      return;
    }
    await startQuiz(subject.id, count, app.querySelector("#shuffle").checked);
  };
  app.querySelector("#start").onclick = start;
  input.onkeydown = (e) => { if (e.key === "Enter") { e.preventDefault(); start(); } };
}

// --- Quiz ---------------------------------------------------------------------------

async function startQuiz(subjectId, count, shuffle) {
  const subject = await db.getSubject(subjectId);
  const all = subject ? await db.getQuestions(subjectId) : [];
  if (!subject || all.length === 0) {
    await dialog({ title: "Xatolik", message: "Bu fan topilmadi. Bosh sahifadan qayta tanlang.", ok: "OK" });
    return go("/home", { replace: true });
  }

  // Random sample when fewer than all; then random or file order (like QuizService).
  let order = all.map((_, i) => i);
  if (count && count < order.length) order = shuffled(order).slice(0, count);
  order = shuffle ? shuffled(order) : order.sort((a, b) => a - b);

  quiz = {
    subjectId,
    title: subject.title,
    shuffled: shuffle,
    startedAt: Date.now(),
    // Answer options are always shown in random order, fixed for the whole test.
    questions: order.map((i) => ({ text: all[i].text, options: shuffled(all[i].options) })),
    answers: {},   // question index → chosen option index
    index: 0,
    finished: false,
  };
  saveQuizState();
  // The test replaces the setup/result page in history, so Back after it goes home.
  go("/quiz", { replace: true });
}

function saveQuizState() {
  try {
    if (quiz && !quiz.finished) sessionStorage.setItem(QUIZ_STATE_KEY, JSON.stringify(quiz));
    else sessionStorage.removeItem(QUIZ_STATE_KEY);
  } catch {
    // Storage full or blocked: the test still works, it just won't survive a reload.
  }
}

function restoreQuiz() {
  try {
    const saved = JSON.parse(sessionStorage.getItem(QUIZ_STATE_KEY) ?? "null");
    if (saved?.questions?.length && !saved.finished) { quiz = saved; return true; }
  } catch {
    // ignore
  }
  return false;
}

function endQuiz() {
  quiz = null;
  saveQuizState();
}

const answeredCount = () => Object.keys(quiz.answers).length;

function renderQuiz() {
  if (!quiz) return go("/home", { replace: true });

  show("quiz", `
    <header class="top quiz-top">
      <h1 class="title-md quiz-title">${esc(quiz.title)}</h1>
      <button class="finish-btn" id="finish">Yakunlash</button>
    </header>
    <nav class="qnav" id="qnav" aria-label="Savollar">
      ${quiz.questions.map((_, i) => `<button class="qnav-item" data-i="${i}" aria-label="Savol ${i + 1}">${i + 1}</button>`).join("")}
    </nav>
    <p class="counter" id="counter"></p>
    <main class="scroll pad" id="qscroll">
      <div class="question" id="question"></div>
      <div class="options" id="options"></div>
    </main>
    <footer class="bottom two">
      <button class="btn btn-gray" id="prev">‹ Oldingi</button>
      <button class="btn btn-primary" id="next">Keyingi ›</button>
    </footer>`, { alt: true });

  app.querySelector("#finish").onclick = askFinish;
  app.querySelector("#prev").onclick = () => showQuestion(quiz.index - 1);
  app.querySelector("#next").onclick = () => showQuestion(quiz.index + 1);
  app.querySelector("#qnav").onclick = (e) => {
    const item = e.target.closest(".qnav-item");
    if (item) showQuestion(Number(item.dataset.i));
  };
  app.querySelector("#options").onclick = (e) => {
    const opt = e.target.closest(".option");
    if (opt) selectOption(Number(opt.dataset.i));
  };

  showQuestion(quiz.index);
}

function showQuestion(index) {
  if (!quiz || renderedRoute !== "quiz") return;
  const total = quiz.questions.length;
  if (index < 0 || index >= total) return;

  quiz.index = index;
  saveQuizState();

  const q = quiz.questions[index];
  const chosen = quiz.answers[index];
  const answered = chosen !== undefined;

  app.querySelector("#counter").textContent = `Savol ${index + 1} / ${total}`;
  app.querySelector("#question").textContent = q.text;
  app.querySelector("#options").innerHTML = q.options.map((o, i) => {
    let state = "";
    if (answered) {
      if (i === chosen) state = o.correct ? "correct" : "wrong";
      else if (o.correct) state = "correct";
    }
    return `<button class="option ${state}" data-i="${i}" ${answered ? 'aria-disabled="true"' : ""}>${esc(o.text)}</button>`;
  }).join("");

  app.querySelector("#prev").disabled = index === 0;
  app.querySelector("#next").disabled = index === total - 1;
  updateNav();
  app.querySelector("#qscroll").scrollTop = 0;
}

function updateNav() {
  const nav = app.querySelector("#qnav");
  nav.querySelectorAll(".qnav-item").forEach((el, i) => {
    const a = quiz.answers[i];
    el.className = "qnav-item" +
      (i === quiz.index ? " current" : a === undefined ? "" : quiz.questions[i].options[a].correct ? " correct" : " wrong");
  });
  const current = nav.children[quiz.index];
  if (current) {
    nav.scrollTo({
      left: current.offsetLeft - nav.clientWidth / 2 + current.offsetWidth / 2,
      behavior: "smooth",
    });
  }
}

async function selectOption(optionIndex) {
  if (!quiz || quiz.finished) return;
  const index = quiz.index;
  if (quiz.answers[index] !== undefined) return;

  quiz.answers[index] = optionIndex;
  saveQuizState();
  showQuestion(index);

  const current = quiz;
  await delay(1000);
  if (quiz !== current || quiz.finished) return;

  if (answeredCount() >= quiz.questions.length) return completeQuiz();

  // Go to the next unanswered question (wraps around to skipped ones),
  // unless the user has already moved on by themselves.
  if (quiz.index !== index || renderedRoute !== "quiz") return;
  const total = quiz.questions.length;
  for (let step = 1; step <= total; step++) {
    const i = (index + step) % total;
    if (quiz.answers[i] === undefined) return showQuestion(i);
  }
}

async function askFinish() {
  if (!quiz || quiz.finished || dialogOpen()) return;

  if (answeredCount() === 0) {
    const leave = await dialog({
      title: "Chiqish",
      message: "Hali birorta savolga javob bermadingiz. Testdan chiqasizmi? Natija saqlanmaydi.",
      ok: "Ha, chiqish",
      cancel: "Davom etish",
    });
    if (leave && quiz) {
      const id = quiz.subjectId;
      endQuiz();
      go(`/setup/${id}`, { replace: true });
    }
    return;
  }

  const unanswered = quiz.questions.length - answeredCount();
  const confirmed = await dialog({
    title: "Yakunlash",
    message: unanswered > 0
      ? `${unanswered} ta savolga javob berilmagan. Testni yakunlaysizmi? Javobsiz savollar noto'g'ri hisoblanadi.`
      : "Testni yakunlaysizmi?",
    ok: "Ha, yakunlash",
    cancel: "Davom etish",
  });
  if (confirmed) await completeQuiz();
}

async function completeQuiz() {
  if (!quiz || quiz.finished) return;
  quiz.finished = true;

  const total = quiz.questions.length;
  const answered = answeredCount();
  let correct = 0;
  quiz.questions.forEach((q, i) => {
    const a = quiz.answers[i];
    if (a !== undefined && q.options[a].correct) correct++;
  });

  try {
    const saved = await db.saveResult({
      subjectId: quiz.subjectId,
      subjectTitle: quiz.title,
      total,
      correct,
      wrong: answered - correct,
      unanswered: total - answered,
      percentage: total === 0 ? 0 : (correct / total) * 100,
      shuffled: quiz.shuffled,
      startedAt: quiz.startedAt,
      finishedAt: Date.now(),
    });
    endQuiz();
    go(`/result/${saved.id}`, { replace: true });
  } catch (e) {
    quiz.finished = false;
    await dialog({ title: "Natija saqlanmadi", message: e?.message ?? String(e), ok: "OK" });
  }
}

document.addEventListener("keydown", (e) => {
  if (renderedRoute !== "quiz" || !quiz || dialogOpen()) return;
  if (e.ctrlKey || e.metaKey || e.altKey) return;
  if (e.key === "ArrowRight") { e.preventDefault(); showQuestion(quiz.index + 1); }
  else if (e.key === "ArrowLeft") { e.preventDefault(); showQuestion(quiz.index - 1); }
  else if (/^[1-9]$/.test(e.key)) {
    const i = Number(e.key) - 1;
    if (i < quiz.questions[quiz.index].options.length) selectOption(i);
  }
});

window.addEventListener("beforeunload", (e) => {
  // The test survives a reload (sessionStorage), but closing the tab loses it.
  if (quiz && !quiz.finished && answeredCount() > 0) e.preventDefault();
});

// --- Result -------------------------------------------------------------------------

async function renderResult(token, id) {
  const r = Number.isFinite(id) ? await db.getResult(id) : null;
  if (token !== renderToken) return;
  if (!r) return go("/home", { replace: true });

  const p = r.percentage;
  const message = p >= 70 ? "Ajoyib natija! 🎉" : p >= 50 ? "Yaxshi natija! 👍" : "Ko'proq mashq qiling! 💪";
  const cls = scoreClass(p);

  show("result", `
    <main class="scroll pad result">
      <div class="result-head">
        <h1 class="title-lg">Test yakunlandi!</h1>
        <p class="muted">${esc(r.subjectTitle)}</p>
      </div>

      <section class="result-hero ${cls}">
        <p class="result-message">${esc(message)}</p>
        <p class="result-percent">${p.toFixed(1)} %</p>
      </section>

      <section class="stats">
        <div class="stat"><span>Jami savollar:</span><b>${r.total}</b></div>
        <div class="stat good"><span>To'g'ri javoblar:</span><b>${r.correct}</b></div>
        <div class="stat bad"><span>Noto'g'ri javoblar:</span><b>${r.wrong}</b></div>
        ${r.unanswered > 0 ? `<div class="stat muted"><span>Javobsiz:</span><b>${r.unanswered}</b></div>` : ""}
        <div class="stat small"><span>Vaqt:</span><span>${formatDuration(r.finishedAt - r.startedAt)}</span></div>
        <div class="stat small"><span>Sana:</span><span>${formatDateTime(r.finishedAt)}</span></div>
      </section>

      <section class="stats">
        <p class="center dim">Muvaffaqiyat darajasi</p>
        <div class="meter"><div class="meter-fill ${cls}" style="width:${Math.min(100, Math.max(0, p))}%"></div></div>
      </section>
    </main>
    <footer class="bottom two">
      <button class="btn btn-gray" id="home">Bosh sahifa</button>
      <button class="btn btn-primary" id="retry">Qayta topshirish</button>
    </footer>`, { alt: true });

  app.querySelector("#home").onclick = () => go("/home");
  app.querySelector("#retry").onclick = () => startQuiz(r.subjectId, r.total, r.shuffled);
}

// --- History ------------------------------------------------------------------------

async function renderHistory(token) {
  const all = await db.getAllResults();
  if (token !== renderToken) return;

  const average = all.length ? all.reduce((s, r) => s + r.percentage, 0) / all.length : 0;
  const rows = all.map((r) => `
    <button class="card result-card" data-id="${r.id}">
      <span class="subject-text">
        <span class="card-title">${esc(r.subjectTitle)}</span>
        <span class="card-sub">✅ ${r.correct}&nbsp;&nbsp;❌ ${r.wrong}${r.unanswered > 0 ? `&nbsp;&nbsp;⏭ ${r.unanswered}` : ""}&nbsp;&nbsp;· ${r.total} ta savol · ${formatDuration(r.finishedAt - r.startedAt)}</span>
        <span class="card-date">${formatDateTime(r.finishedAt)}</span>
      </span>
      <span class="result-pct ${scoreClass(r.percentage)}">${Math.round(r.percentage)}%</span>
    </button>`).join("");

  show("history", `
    <header class="top top-back">
      <button class="back-btn" id="back" aria-label="Orqaga">${ICON_BACK}</button>
      <h1 class="title-lg">Natijalar</h1>
      ${all.length ? `<button class="text-btn danger" id="clear">Tozalash</button>` : ""}
    </header>
    ${all.length ? `<p class="hint">${all.length} ta test · o'rtacha ${Math.round(average)}%</p>` : ""}
    <main class="scroll">
      ${all.length
        ? `<div class="subject-grid">${rows}</div>`
        : `<div class="empty"><p class="muted">Hali natijalar yo'q. Test topshiring!</p></div>`}
    </main>`, { wide: true });

  app.querySelector("#back").onclick = () => go("/home");
  app.querySelectorAll(".result-card").forEach((el) => {
    el.onclick = () => go(`/result/${el.dataset.id}`);
  });

  const clear = app.querySelector("#clear");
  if (clear) {
    clear.onclick = async () => {
      const ok = await dialog({
        title: "Natijalarni o'chirish",
        message: "Barcha natijalar o'chiriladi. Bu amalni qaytarib bo'lmaydi.",
        ok: "O'chirish",
        cancel: "Bekor qilish",
        danger: true,
      });
      if (!ok) return;
      await db.deleteAllResults();
      render();
    };
  }
}

// --- Start --------------------------------------------------------------------------

db.requestPersistence();

if ("serviceWorker" in navigator && (location.protocol === "https:" || location.hostname === "localhost")) {
  navigator.serviceWorker.register("sw.js").catch(() => {});
}

render();
