(() => {
  "use strict";

  const storageKey = "translog.sidebar.collapsed";
  const body = document.body;
  const sidebarToggle = document.getElementById("sidebarToggle");
  const globalSearch = document.querySelector(".header-search input");

  const updateSidebarState = (collapsed) => {
    body.classList.toggle("sidebar-collapsed", collapsed);

    if (!sidebarToggle) {
      return;
    }

    sidebarToggle.setAttribute("aria-pressed", collapsed.toString());
    sidebarToggle.setAttribute(
      "aria-label",
      collapsed ? "Mở rộng thanh bên" : "Thu gọn thanh bên"
    );
  };

  try {
    updateSidebarState(localStorage.getItem(storageKey) === "true");
  } catch {
    updateSidebarState(false);
  }

  sidebarToggle?.addEventListener("click", () => {
    const collapsed = !body.classList.contains("sidebar-collapsed");
    updateSidebarState(collapsed);

    try {
      localStorage.setItem(storageKey, collapsed.toString());
    } catch {
      // The layout remains functional when browser storage is unavailable.
    }
  });

  document.addEventListener("keydown", (event) => {
    if ((event.metaKey || event.ctrlKey) && event.key.toLowerCase() === "k") {
      event.preventDefault();
      globalSearch?.focus();
    }
  });
})();
