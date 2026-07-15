(() => {
  "use strict";

  const flashMessage = document.getElementById("userFlashMessage");
  if (flashMessage?.dataset.message && typeof window.toastr !== "undefined") {
    toastr.options = {
      closeButton: true,
      escapeHtml: true,
      progressBar: true,
      newestOnTop: true,
      positionClass: "toast-top-right",
      timeOut: 3500
    };

    const type = flashMessage.dataset.type === "error" ? "error" : "success";
    toastr[type](flashMessage.dataset.message);
    flashMessage.remove();
  }

  document.querySelectorAll("[data-password-toggle]").forEach((button) => {
    button.addEventListener("click", () => {
      const targetId = button.dataset.passwordToggle;
      const input = targetId ? document.getElementById(targetId) : null;

      if (!input) {
        return;
      }

      const showPassword = input.type === "password";
      input.type = showPassword ? "text" : "password";
      button.setAttribute("aria-pressed", showPassword.toString());
      button.setAttribute(
        "aria-label",
        showPassword ? "Ẩn mật khẩu" : "Hiển thị mật khẩu"
      );

      const icon = button.querySelector("i");
      icon?.classList.toggle("bi-eye", !showPassword);
      icon?.classList.toggle("bi-eye-slash", showPassword);
      input.focus({ preventScroll: true });
    });
  });

  document.querySelectorAll(".js-toggle-user-status").forEach((form) => {
    form.addEventListener("submit", (event) => {
      event.preventDefault();

      const userName = form.dataset.user ?? "tài khoản này";
      const isActive = form.dataset.active === "true";
      const actionText = isActive ? "ngừng hoạt động" : "kích hoạt";
      const confirmation = `Bạn có chắc muốn ${actionText} tài khoản ${userName}?`;

      if (typeof window.Swal === "undefined") {
        if (window.confirm(confirmation)) {
          form.submit();
        }
        return;
      }

      Swal.fire({
        title: isActive ? "Ngừng hoạt động tài khoản" : "Kích hoạt tài khoản",
        text: confirmation,
        icon: "warning",
        showCancelButton: true,
        confirmButtonColor: isActive ? "#dc3545" : "#198754",
        cancelButtonColor: "#64748b",
        confirmButtonText: isActive ? "Ngừng hoạt động" : "Kích hoạt",
        cancelButtonText: "Hủy",
        reverseButtons: true,
        focusCancel: true
      }).then((result) => {
        if (result.isConfirmed) {
          form.submit();
        }
      });
    });
  });

  document.querySelectorAll(".js-trim-input").forEach((input) => {
    input.addEventListener("blur", () => {
      input.value = input.value.trim();
    });
  });

  const pageSize = document.getElementById("userPageSize");
  const filterForm = document.getElementById("userFilterForm");
  pageSize?.addEventListener("change", () => filterForm?.submit());
})();
