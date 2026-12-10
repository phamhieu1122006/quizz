/* CardNest – logic trang tạo đề thi (exam-form.html)
 * Khi làm ASP.NET Core MVC: form này sẽ POST về ExamsController.Create (kèm danh sách Id câu hỏi đã chọn),
 * và kiểm tra dữ liệu thêm một lần nữa ở server (Data Annotations / ModelState).
 */
document.addEventListener("DOMContentLoaded", () => {
  const $ = id => document.getElementById(id);
  const rows = [...document.querySelectorAll("#bankTable tbody tr")];
  const picks = rows.map(r => r.querySelector(".pick"));

  /* ----- Toast ----- */
  const toastEl = document.createElement("div");
  toastEl.className = "toast";
  document.body.appendChild(toastEl);
  let tt;
  function toast(msg) {
    toastEl.textContent = msg;
    toastEl.classList.add("show");
    clearTimeout(tt);
    tt = setTimeout(() => toastEl.classList.remove("show"), 2400);
  }

  /* ----- Tóm tắt ----- */
  function updateSummary() {
    const chosen = rows.filter(r => r.querySelector(".pick").checked);
    const n = chosen.length;
    const c = d => chosen.filter(r => r.dataset.diff === d).length;
    $("sCount").textContent = n;
    $("sSplit").textContent = `${c("Dễ")} / ${c("Trung bình")} / ${c("Khó")}`;
    $("sPoint").textContent = n ? (10 / n).toFixed(2) : "–";
    $("checkAll").checked = n > 0 && n === rows.filter(r => !r.hidden).length;
    return n;
  }
  picks.forEach(p => p.addEventListener("change", updateSummary));

  $("checkAll").addEventListener("change", e => {
    rows.forEach(r => { if (!r.hidden) r.querySelector(".pick").checked = e.target.checked; });
    updateSummary();
  });

  /* ----- Lọc bảng ----- */
  function filter() {
    const q = $("qSearch").value.trim().toLowerCase();
    const d = $("qDiff").value;
    rows.forEach(r => {
      r.hidden = !((!q || r.textContent.toLowerCase().includes(q)) && (!d || r.dataset.diff === d));
    });
    updateSummary();
  }
  $("qSearch").addEventListener("input", filter);
  $("qDiff").addEventListener("change", filter);

  /* ----- Chọn ngẫu nhiên theo độ khó ----- */
  function shuffle(a) {
    a = a.slice();
    for (let i = a.length - 1; i > 0; i--) {
      const j = Math.floor(Math.random() * (i + 1));
      [a[i], a[j]] = [a[j], a[i]];
    }
    return a;
  }
  $("rBtn").addEventListener("click", () => {
    const want = { "Dễ": +$("rEasy").value || 0, "Trung bình": +$("rMid").value || 0, "Khó": +$("rHard").value || 0 };
    // Bỏ lọc để chọn trên toàn bộ ngân hàng
    $("qSearch").value = ""; $("qDiff").value = "";
    rows.forEach(r => { r.hidden = false; r.querySelector(".pick").checked = false; });
    let short = [];
    Object.entries(want).forEach(([diff, n]) => {
      const pool = shuffle(rows.filter(r => r.dataset.diff === diff));
      pool.slice(0, n).forEach(r => (r.querySelector(".pick").checked = true));
      if (n > pool.length) short.push(`${diff} (chỉ có ${pool.length})`);
    });
    updateSummary();
    toast(short.length ? "Không đủ câu: " + short.join(", ") : "Đã chọn ngẫu nhiên các câu hỏi");
  });

  /* ----- Kiểm tra dữ liệu ----- */
  function setErr(input, msg) {
    const f = input.closest(".field");
    f.classList.toggle("invalid", !!msg);
    const e = f.querySelector(".error");
    if (e) e.textContent = msg || "";
    return !msg;
  }
  document.querySelectorAll("#examForm input, #examForm select").forEach(el =>
    el.addEventListener("input", () => setErr(el, ""))
  );

  function validate(full) {
    const name = $("fName");
    let ok = setErr(name, name.value.trim().length >= 3 ? "" : "Tên đề thi cần ít nhất 3 ký tự");
    if (!full) return ok;

    ok = setErr($("fClass"), $("fClass").value ? "" : "Vui lòng chọn lớp") && ok;
    const mins = Number($("fMinutes").value);
    ok = setErr($("fMinutes"), mins >= 1 && mins <= 300 ? "" : "Thời gian từ 1 đến 300 phút") && ok;
    const open = $("fOpen").value, close = $("fClose").value;
    ok = setErr($("fOpen"), open ? "" : "Chọn giờ mở đề") && ok;
    let closeMsg = "";
    if (!close) closeMsg = "Chọn giờ đóng đề";
    else if (open && new Date(close) <= new Date(open)) closeMsg = "Giờ đóng phải sau giờ mở";
    ok = setErr($("fClose"), closeMsg) && ok;

    if (updateSummary() === 0) {
      $("formError").textContent = "Hãy chọn ít nhất 1 câu hỏi.";
      ok = false;
    } else {
      $("formError").textContent = "";
    }
    return ok;
  }

  function collect(status) {
    return {
      status,
      name: $("fName").value.trim(),
      subject: $("fSubject").value,
      className: $("fClass").value,
      minutes: Number($("fMinutes").value),
      attempts: Number($("fAttempts").value),
      open: $("fOpen").value,
      close: $("fClose").value,
      description: $("fDesc").value.trim(),
      shuffle: $("oShuffle").checked,
      showAnswers: $("oShowAns").checked,
      autoSubmit: $("oAuto").checked,
      questions: rows.filter(r => r.querySelector(".pick").checked).map(r => r.cells[1].textContent.trim()),
    };
  }

  /* ----- Lưu nháp / xuất bản (demo: lưu localStorage) ----- */
  function saveExam(data) {
    try {
      const list = JSON.parse(localStorage.getItem("cn_exams")) || [];
      list.push(Object.assign({ id: Date.now() }, data));
      localStorage.setItem("cn_exams", JSON.stringify(list));
    } catch {}
  }

  $("draftBtn").addEventListener("click", () => {
    if (!validate(false)) return;
    $("formError").textContent = "";
    saveExam(collect("draft"));
    toast("Đã lưu nháp đề thi");
  });

  $("publishBtn").addEventListener("click", () => {
    if (!validate(true)) {
      if (!$("formError").textContent) $("formError").textContent = "Vui lòng kiểm tra lại các trường báo lỗi.";
      window.scrollTo({ top: 0, behavior: "smooth" });
      return;
    }
    $("formError").textContent = "";
    saveExam(collect("published"));
    toast("Đã xuất bản đề thi! Đang quay về danh sách…");
    setTimeout(() => (location.href = "teacher.html#exams"), 1300);
  });

  updateSummary();
});
