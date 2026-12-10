/* CardNest – script dùng chung cho student.html, teacher.html, admin.html */
document.addEventListener("DOMContentLoaded", () => {
  const links = [...document.querySelectorAll(".side-link[data-panel]")];
  const panels = [...document.querySelectorAll(".panel")];
  const title = document.getElementById("pageTitle");
  const sidebar = document.getElementById("sidebar");
  const overlay = document.getElementById("overlay");
  const menuBtn = document.getElementById("menuBtn");

  /* ----- Toast ----- */
  const toastEl = document.createElement("div");
  toastEl.className = "toast";
  document.body.appendChild(toastEl);
  let toastTimer;
  function toast(msg) {
    toastEl.textContent = msg;
    toastEl.classList.add("show");
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => toastEl.classList.remove("show"), 2400);
  }

  /* ----- Sidebar mobile ----- */
  function closeSide() { sidebar.classList.remove("open"); overlay.classList.remove("show"); }
  menuBtn.addEventListener("click", () => {
    sidebar.classList.toggle("open");
    overlay.classList.toggle("show");
  });
  overlay.addEventListener("click", closeSide);

  /* ----- Chuyển panel theo menu ----- */
  function show(id) {
    const target = panels.find(p => p.id === "panel-" + id) || panels[0];
    const key = target.id.replace("panel-", "");
    panels.forEach(p => (p.hidden = p !== target));
    links.forEach(l => l.classList.toggle("active", l.dataset.panel === key));
    if (title) title.textContent = target.dataset.title || "";
    closeSide();
    window.scrollTo(0, 0);
  }
  links.forEach(l =>
    l.addEventListener("click", e => {
      e.preventDefault();
      history.replaceState(null, "", "#" + l.dataset.panel);
      show(l.dataset.panel);
    })
  );
  document.querySelectorAll("[data-goto]").forEach(el =>
    el.addEventListener("click", e => {
      e.preventDefault();
      history.replaceState(null, "", "#" + el.dataset.goto);
      show(el.dataset.goto);
    })
  );
  show(location.hash.slice(1) || links[0].dataset.panel);

  /* ----- Nút chuyển sang trang khác: data-href ----- */
  document.querySelectorAll("[data-href]").forEach(el =>
    el.addEventListener("click", e => {
      e.preventDefault();
      location.href = el.dataset.href;
    })
  );

  /* ----- Đăng xuất ----- */
  document.querySelectorAll("[data-logout]").forEach(a =>
    a.addEventListener("click", e => {
      if (!confirm("Bạn có chắc muốn đăng xuất?")) e.preventDefault();
    })
  );

  /* ----- Lọc bảng theo ô tìm kiếm / chọn ----- */
  document.querySelectorAll("[data-filter]").forEach(input => {
    const table = document.getElementById(input.dataset.filter);
    if (!table) return;
    const run = () => {
      // gom tất cả ô lọc cùng bảng
      const boxes = document.querySelectorAll(`[data-filter="${input.dataset.filter}"]`);
      table.querySelectorAll("tbody tr").forEach(tr => {
        const text = tr.textContent.toLowerCase();
        const ok = [...boxes].every(b => !b.value || text.includes(b.value.toLowerCase()));
        tr.hidden = !ok;
      });
    };
    input.addEventListener("input", run);
    input.addEventListener("change", run);
  });

  /* ----- Nút / form chỉ hiện thông báo (chỗ này sau sẽ gọi Controller) ----- */
  document.querySelectorAll("[data-toast]").forEach(el =>
    el.addEventListener("click", e => {
      e.preventDefault();
      toast(el.dataset.toast);
    })
  );
  document.querySelectorAll("form[data-toast-submit]").forEach(f =>
    f.addEventListener("submit", e => {
      e.preventDefault();
      toast(f.dataset.toastSubmit);
    })
  );
  document.querySelectorAll("[data-confirm]").forEach(el =>
    el.addEventListener("click", e => {
      e.preventDefault();
      if (confirm(el.dataset.confirm)) toast(el.dataset.done || "Đã thực hiện.");
    })
  );

  /* ----- Vẽ biểu đồ cột từ data-values ----- */
  document.querySelectorAll(".bars").forEach(box => {
    const values = box.dataset.values.split(",").map(Number);
    const labels = (box.dataset.labels || "").split(",");
    const max = Number(box.dataset.max) || Math.max(...values);
    box.innerHTML = values
      .map((v, i) => `<div class="bar"><b>${v}</b><i style="height:${(v / max) * 100}%"></i><span>${labels[i] || ""}</span></div>`)
      .join("");
  });

  /* ----- Chữ cái đầu cho avatar ----- */
  document.querySelectorAll("[data-initials]").forEach(el => {
    const parts = el.dataset.initials.trim().split(/\s+/);
    el.textContent = (parts[parts.length - 1][0] || "").toUpperCase();
  });
});
