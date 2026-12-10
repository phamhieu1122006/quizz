/* CardNest – logic trang làm bài thi (exam.html)
 *
 * LƯU Ý KHI CHUYỂN SANG ASP.NET CORE MVC:
 *  - QUESTIONS bên dưới chỉ là dữ liệu mẫu. Trên thật, Controller trả câu hỏi KHÔNG kèm đáp án đúng
 *    (không đưa trường "correct" xuống trình duyệt), việc chấm điểm làm ở server.
 *  - Thời điểm hết giờ (endsAt) phải do server quyết định, không tin giờ máy học sinh.
 *  - Autosave bằng localStorage ở đây chỉ để demo; nên gửi đáp án lên server định kỳ (fetch/AJAX).
 */
(() => {
  const EXAM = { id: "giai-tich-1-giua-ky", minutes: 30, shuffle: true };

  const QUESTIONS = [
    { id: 1,  text: "Đạo hàm của hàm số sin(x) là gì?", options: ["cos(x)", "−cos(x)", "−sin(x)", "tan(x)"], correct: 0 },
    { id: 2,  text: "Giới hạn của sin(x)/x khi x → 0 bằng bao nhiêu?", options: ["0", "1", "∞", "Không tồn tại"], correct: 1 },
    { id: 3,  text: "Nguyên hàm của 2x là?", options: ["x² + C", "2x² + C", "x + C", "2 + C"], correct: 0 },
    { id: 4,  text: "Đạo hàm của eˣ là?", options: ["eˣ", "x·eˣ⁻¹", "ln x", "1/x"], correct: 0 },
    { id: 5,  text: "Đạo hàm của ln(x) với x > 0 là?", options: ["1/x", "x", "eˣ", "ln(x)/x"], correct: 0 },
    { id: 6,  text: "Nguyên hàm của cos(x) là?", options: ["sin(x) + C", "−sin(x) + C", "cos(x) + C", "−cos(x) + C"], correct: 0 },
    { id: 7,  text: "Đạo hàm của f(x) = x³ tại x = 2 bằng?", options: ["6", "8", "12", "4"], correct: 2 },
    { id: 8,  text: "Tổng chuỗi hình học Σ (1/2)ⁿ với n từ 0 đến vô cùng bằng?", options: ["1", "2", "1/2", "∞"], correct: 1 },
    { id: 9,  text: "Nếu hàm khả vi đạt cực trị tại x₀ thì điều kiện cần nào sau đây đúng?", options: ["f′(x₀) = 0", "f′(x₀) = 1", "f′(x₀) = −1", "f′(x₀) không xác định"], correct: 0 },
    { id: 10, text: "Tích phân của x từ 0 đến 1 bằng?", options: ["0", "1/2", "1", "2"], correct: 1 },
  ];

  const KEY = "cn_exam_" + EXAM.id;
  const $ = id => document.getElementById(id);
  const LETTERS = ["A", "B", "C", "D"];

  /* ----- Trạng thái + lưu tạm ----- */
  function shuffle(arr) {
    const a = arr.slice();
    for (let i = a.length - 1; i > 0; i--) {
      const j = Math.floor(Math.random() * (i + 1));
      [a[i], a[j]] = [a[j], a[i]];
    }
    return a;
  }
  function load() {
    try { return JSON.parse(localStorage.getItem(KEY)); } catch { return null; }
  }
  function save() {
    try { localStorage.setItem(KEY, JSON.stringify(state)); } catch {}
  }
  function init() {
    const ids = QUESTIONS.map(q => q.id);
    return {
      order: EXAM.shuffle ? shuffle(ids) : ids,
      answers: {},        // { idCauHoi: chiSoDapAn }
      flags: {},          // { idCauHoi: true }
      current: 0,
      startedAt: Date.now(),
      endsAt: Date.now() + EXAM.minutes * 60000,
      submitted: false,
      result: null,
    };
  }

  let state = load();
  if (!state || !Array.isArray(state.order) || state.order.length !== QUESTIONS.length) state = init();
  save();

  const byId = id => QUESTIONS.find(q => q.id === id);
  const total = QUESTIONS.length;
  const currentQ = () => byId(state.order[state.current]);

  /* ----- Hiển thị ----- */
  function renderQuestion() {
    const q = currentQ();
    $("qNo").textContent = "Câu " + (state.current + 1);
    $("qCounter").textContent = `Câu ${state.current + 1} / ${total}`;
    $("qText").textContent = q.text;

    const box = $("options");
    box.innerHTML = "";
    q.options.forEach((text, i) => {
      const div = document.createElement("div");
      div.className = "option" + (state.answers[q.id] === i ? " selected" : "");
      div.setAttribute("role", "radio");
      div.setAttribute("aria-checked", state.answers[q.id] === i);
      div.tabIndex = 0;
      const key = document.createElement("span");
      key.className = "key";
      key.textContent = LETTERS[i];
      const label = document.createElement("span");
      label.textContent = text;
      div.append(key, label);
      div.addEventListener("click", () => choose(i));
      div.addEventListener("keydown", e => {
        if (e.key === "Enter" || e.key === " ") { e.preventDefault(); choose(i); }
      });
      box.appendChild(div);
    });

    $("flagBtn").classList.toggle("on", !!state.flags[q.id]);
    $("flagBtn").textContent = state.flags[q.id] ? "🚩 Đã đánh dấu" : "🚩 Đánh dấu xem lại";
    $("prevBtn").disabled = state.current === 0;
    $("nextBtn").textContent = state.current === total - 1 ? "Xem lại & nộp bài" : "Câu sau →";
  }

  function renderNav() {
    const grid = $("navGrid");
    grid.innerHTML = "";
    state.order.forEach((id, idx) => {
      const b = document.createElement("button");
      b.type = "button";
      b.className = "nav-btn";
      if (state.answers[id] !== undefined) b.classList.add("answered");
      if (state.flags[id]) b.classList.add("flagged");
      if (idx === state.current) b.classList.add("current");
      b.textContent = idx + 1;
      b.setAttribute("aria-label", `Chuyển tới câu ${idx + 1}`);
      b.addEventListener("click", () => go(idx));
      grid.appendChild(b);
    });
    const done = Object.keys(state.answers).length;
    $("progressText").textContent = `Đã làm ${done}/${total}`;
    $("progressBar").style.width = (done / total) * 100 + "%";
  }

  function refresh() { renderQuestion(); renderNav(); }

  /* ----- Hành động ----- */
  function go(idx) {
    if (state.submitted) return;
    state.current = Math.max(0, Math.min(total - 1, idx));
    save(); refresh();
  }
  function choose(i) {
    if (state.submitted) return;
    state.answers[currentQ().id] = i;
    save(); refresh();
  }
  function toggleFlag() {
    if (state.submitted) return;
    const id = currentQ().id;
    if (state.flags[id]) delete state.flags[id]; else state.flags[id] = true;
    save(); refresh();
  }

  $("prevBtn").addEventListener("click", () => go(state.current - 1));
  $("nextBtn").addEventListener("click", () => {
    if (state.current === total - 1) openConfirm(); else go(state.current + 1);
  });
  $("flagBtn").addEventListener("click", toggleFlag);

  document.addEventListener("keydown", e => {
    if (state.submitted || !$("confirmModal").hidden) return;
    if (e.key === "ArrowLeft") go(state.current - 1);
    else if (e.key === "ArrowRight") go(state.current + 1);
    else if (["1", "2", "3", "4"].includes(e.key)) choose(Number(e.key) - 1);
    else if (e.key.toLowerCase() === "f") toggleFlag();
  });

  /* ----- Nộp bài ----- */
  function openConfirm() {
    const done = Object.keys(state.answers).length;
    $("cfAnswered").textContent = done;
    $("cfBlank").textContent = total - done;
    $("cfFlagged").textContent = Object.keys(state.flags).length;
    $("confirmModal").hidden = false;
  }
  $("submitTop").addEventListener("click", openConfirm);
  $("submitSide").addEventListener("click", openConfirm);
  $("cfCancel").addEventListener("click", () => ($("confirmModal").hidden = true));
  $("cfOk").addEventListener("click", () => submit(false));

  function submit(auto) {
    if (state.submitted) return;
    let correct = 0, wrong = 0;
    QUESTIONS.forEach(q => {
      const a = state.answers[q.id];
      if (a === undefined) return;
      if (a === q.correct) correct++; else wrong++;
    });
    const blank = total - correct - wrong;
    const usedSec = Math.min(Math.round((Date.now() - state.startedAt) / 1000), EXAM.minutes * 60);
    state.submitted = true;
    state.result = {
      score: Math.round((correct / total) * 100) / 10,
      correct, wrong, blank, usedSec, auto: !!auto,
    };
    save();
    $("confirmModal").hidden = true;
    showResult();
  }

  function fmt(sec) {
    const m = Math.floor(sec / 60), s = sec % 60;
    return String(m).padStart(2, "0") + ":" + String(s).padStart(2, "0");
  }

  function showResult() {
    const r = state.result;
    $("rsScore").textContent = r.score;
    $("rsCorrect").textContent = r.correct;
    $("rsWrong").textContent = r.wrong;
    $("rsBlank").textContent = r.blank;
    $("rsTime").textContent = fmt(r.usedSec);
    $("rsNote").textContent = r.auto ? "Hết giờ nên hệ thống đã tự động nộp bài." : "";
    $("resultModal").hidden = false;
    $("submitTop").disabled = true;
    $("submitSide").disabled = true;
    stopTimer();
  }

  $("rsReset").addEventListener("click", () => {
    try { localStorage.removeItem(KEY); } catch {}
    location.reload();
  });

  /* ----- Đồng hồ đếm ngược ----- */
  let timerId;
  function tick() {
    const left = Math.max(0, Math.round((state.endsAt - Date.now()) / 1000));
    $("timerText").textContent = fmt(left);
    const t = $("timer");
    t.classList.toggle("warn", left <= 300 && left > 60);
    t.classList.toggle("danger", left <= 60);
    if (left <= 0) submit(true);
  }
  function stopTimer() { clearInterval(timerId); }

  /* ----- Cảnh báo khi rời trang giữa chừng ----- */
  window.addEventListener("beforeunload", e => {
    if (!state.submitted) { e.preventDefault(); e.returnValue = ""; }
  });

  /* ----- Khởi động ----- */
  refresh();
  if (state.submitted) {
    showResult();
  } else {
    tick();
    timerId = setInterval(tick, 500);
  }
})();
