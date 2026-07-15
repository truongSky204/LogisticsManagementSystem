(() => {
  "use strict";

  const flashMessage = document.getElementById("driverFlashMessage");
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

  document.querySelectorAll(".js-delete-driver").forEach((form) => {
    form.addEventListener("submit", (event) => {
      event.preventDefault();

      const driverName = form.dataset.driver ?? "tài xế này";
      const confirmation = `Bạn có chắc muốn xóa tài xế ${driverName}?`;

      if (typeof window.Swal === "undefined") {
        if (window.confirm(confirmation)) {
          form.submit();
        }
        return;
      }

      Swal.fire({
        title: "Xác nhận xóa tài xế",
        text: `Hồ sơ ${driverName} sẽ được xóa mềm khỏi danh sách.`,
        icon: "warning",
        showCancelButton: true,
        confirmButtonColor: "#dc3545",
        cancelButtonColor: "#64748b",
        confirmButtonText: "Xóa tài xế",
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

  document.querySelectorAll(".js-driver-code, .js-driving-license").forEach((input) => {
    input.addEventListener("blur", () => {
      input.value = input.value.trim().toUpperCase().replace(/\s+/g, " ");
    });
  });

  document.querySelectorAll(".js-trim-driver-input").forEach((input) => {
    input.addEventListener("blur", () => {
      input.value = input.value.trim();
    });
  });

  const pageSize = document.getElementById("driverPageSize");
  const filterForm = document.getElementById("driverFilterForm");
  pageSize?.addEventListener("change", () => filterForm?.submit());

  const quickViewModal = document.getElementById("driverQuickViewModal");
  quickViewModal?.addEventListener("show.bs.modal", (event) => {
    const trigger = event.relatedTarget;
    if (!(trigger instanceof HTMLElement)) {
      return;
    }

    const setText = (selector, value, fallback = "Chưa cập nhật") => {
      const element = quickViewModal.querySelector(selector);
      if (element) {
        element.textContent = value?.trim() || fallback;
      }
    };

    setText("[data-quick-name]", trigger.dataset.driverName);
    setText("[data-quick-code]", trigger.dataset.driverCode);
    setText("[data-quick-phone]", trigger.dataset.driverPhone);
    setText("[data-quick-email]", trigger.dataset.driverEmail);
    setText("[data-quick-license]", trigger.dataset.driverLicense);
    setText("[data-quick-license-class]", trigger.dataset.driverLicenseClass);
    setText("[data-quick-expiry]", trigger.dataset.driverExpiry);
    setText("[data-quick-vehicle]", trigger.dataset.driverVehicle, "Chưa phân công");
    setText("[data-quick-status]", trigger.dataset.driverStatus);

    const statusBadge = quickViewModal.querySelector("[data-quick-status-badge]");
    if (statusBadge) {
      const allowedClasses = new Set([
        "status-success",
        "status-info",
        "status-warning",
        "status-danger",
        "status-secondary"
      ]);
      const statusClass = allowedClasses.has(trigger.dataset.driverStatusClass)
        ? trigger.dataset.driverStatusClass
        : "status-secondary";
      statusBadge.className = `drivers-status-badge ${statusClass}`;
    }

    const detailsLink = quickViewModal.querySelector("[data-quick-details-link]");
    if (detailsLink instanceof HTMLAnchorElement) {
      detailsLink.href = trigger.dataset.driverDetailsUrl || "#";
    }
  });
})();
