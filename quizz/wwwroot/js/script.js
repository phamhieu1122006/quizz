/* CardNest – script dùng chung cho index.html và login.html */
document.addEventListener("DOMContentLoaded", () => {

  /* ===== Chung ===== */
  const year = document.getElementById("year");
  if (year) year.textContent = new Date().getFullYear();

  // Menu di động
  const navToggle = document.getElementById("navToggle");
  const navLinks = document.getElementById("navLinks");
  if (navToggle && navLinks) {
    navToggle.addEventListener("click", () => navLinks.classList.toggle("open"));
    navLinks.querySelectorAll("a").forEach(a =>
      a.addEventListener("click", () => navLinks.classList.remove("open"))
    );
  }

  /* ===== Trang chủ ===== */
  // Lật thẻ
  document.querySelectorAll(".flip").forEach(card => {
    const toggle = () => card.classList.toggle("flipped");
    card.addEventListener("click", toggle);
    card.addEventListener("keydown", e => {
      if (e.key === "Enter" || e.key === " ") { e.preventDefault(); toggle(); }
    });
  });

  // Lọc + tìm kiếm bộ thẻ
  const decks = document.querySelectorAll(".deck");
  const chips = document.querySelectorAll(".chip");
  const searchInput = document.getElementById("searchInput");
  const searchForm = document.getElementById("searchForm");
  const emptyMsg = document.getElementById("emptyMsg");
  let filter = "all";

  function applyFilter() {
    const q = (searchInput ? searchInput.value : "").trim().toLowerCase();
    let shown = 0;
    decks.forEach(d => {
      const okCat = filter === "all" || d.dataset.cat === filter;
      const okText = !q || d.dataset.title.includes(q) || d.textContent.toLowerCase().includes(q);
      const show = okCat && okText;
      d.hidden = !show;
      if (show) shown++;
    });
    if (emptyMsg) emptyMsg.hidden = shown !== 0;
  }

  chips.forEach(chip =>
    chip.addEventListener("click", () => {
      chips.forEach(c => c.classList.remove("active"));
      chip.classList.add("active");
      filter = chip.dataset.filter;
      applyFilter();
    })
  );
  if (searchInput) searchInput.addEventListener("input", applyFilter);
  if (searchForm)
    searchForm.addEventListener("submit", e => {
      e.preventDefault();
      applyFilter();
      const target = document.getElementById("decks");
      if (target) target.scrollIntoView({ behavior: "smooth" });
    });

  /* ===== Trang đăng nhập / đăng ký ===== */
  const loginForm = document.getElementById("loginForm");
  const registerForm = document.getElementById("registerForm");
  if (!loginForm || !registerForm) return;

  const tabLogin = document.getElementById("tabLogin");
  const tabRegister = document.getElementById("tabRegister");

  function showMode(mode) {
    const isLogin = mode !== "register";
    loginForm.hidden = !isLogin;
    registerForm.hidden = isLogin;
    tabLogin.classList.toggle("active", isLogin);
    tabRegister.classList.toggle("active", !isLogin);
    document.title = (isLogin ? "Đăng nhập" : "Đăng ký") + " – CardNest";
  }
  tabLogin.addEventListener("click", () => showMode("login"));
  tabRegister.addEventListener("click", () => showMode("register"));
  showMode(new URLSearchParams(location.search).get("mode"));

  // Hiện / ẩn mật khẩu
  document.querySelectorAll(".pw-toggle").forEach(btn =>
    btn.addEventListener("click", () => {
      const input = btn.parentElement.querySelector("input");
      const hidden = input.type === "password";
      input.type = hidden ? "text" : "password";
      btn.textContent = hidden ? "🙈" : "👁";
    })
  );

  // Tiện ích kiểm tra
  const emailRe = /^[^\s@]+@[^\s@]+\.[^\s@]+$/;

  function setError(input, msg) {
    const field = input.closest(".field");
    const out = field.querySelector(".error");
    field.classList.toggle("invalid", !!msg);
    out.textContent = msg || "";
    return !msg;
  }

  function message(form, text, ok) {
    const el = form.querySelector(".form-msg");
    el.textContent = text;
    el.className = "form-msg " + (ok ? "ok" : "err");
  }

  // Xóa lỗi khi người dùng gõ lại
  document.querySelectorAll(".field input").forEach(i =>
    i.addEventListener("input", () => setError(i, ""))
  );

  // Dữ liệu demo lưu ở localStorage (chỉ để minh họa, không an toàn cho thực tế)
  const store = {
    users() { try { return JSON.parse(localStorage.getItem("cn_users")) || []; } catch { return []; } },
    save(u) { try { localStorage.setItem("cn_users", JSON.stringify(u)); } catch {} },
  };

  loginForm.addEventListener("submit", e => {
    e.preventDefault();
    const f = loginForm.elements;
    const okEmail = setError(f.email, emailRe.test(f.email.value.trim()) ? "" : "Email không hợp lệ");
    const okPass = setError(f.password, f.password.value ? "" : "Vui lòng nhập mật khẩu");
    if (!okEmail || !okPass) return;

    const user = store.users().find(
      u => u.email === f.email.value.trim().toLowerCase() && u.password === f.password.value
    );
    if (!user) return message(loginForm, "Email hoặc mật khẩu không đúng.", false);

    message(loginForm, `Xin chào ${user.name}! Đang chuyển về trang chủ…`, true);
    // Demo: chuyển trang theo vai trò. Khi làm ASP.NET Core MVC, vai trò sẽ lấy từ Identity/Claims.
    const pages = { student: "student.html", teacher: "teacher.html", admin: "admin.html" };
    setTimeout(() => (location.href = pages[f.role.value] || "index.html"), 1200);
  });

  registerForm.addEventListener("submit", e => {
    e.preventDefault();
    const f = registerForm.elements;
    const name = f.name.value.trim();
    const email = f.email.value.trim().toLowerCase();

    const checks = [
      setError(f.name, name.length >= 2 ? "" : "Tên cần ít nhất 2 ký tự"),
      setError(f.email, emailRe.test(email) ? "" : "Email không hợp lệ"),
      setError(f.password, f.password.value.length >= 8 ? "" : "Mật khẩu cần ít nhất 8 ký tự"),
      setError(f.confirm, f.confirm.value === f.password.value && f.confirm.value ? "" : "Mật khẩu nhập lại không khớp"),
    ];
    const termsErr = document.getElementById("termsError");
    termsErr.textContent = f.terms.checked ? "" : "Bạn cần đồng ý với điều khoản";
    if (checks.includes(false) || !f.terms.checked) return;

    const users = store.users();
    if (users.some(u => u.email === email)) {
      return message(registerForm, "Email này đã được đăng ký.", false);
    }
    users.push({ name, email, password: f.password.value });
    store.save(users);

    message(registerForm, "Tạo tài khoản thành công! Hãy đăng nhập.", true);
    registerForm.reset();
    setTimeout(() => showMode("login"), 1200);
  });

  document.getElementById("forgot").addEventListener("click", e => {
    e.preventDefault();
    message(loginForm, "Tính năng khôi phục mật khẩu sẽ có trong phiên bản sau.", false);
  });
});
