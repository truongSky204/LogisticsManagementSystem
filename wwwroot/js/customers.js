(() => {
  "use strict";

  const flashMessage = document.getElementById("customerFlashMessage");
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

  document.querySelectorAll(".js-delete-customer").forEach((form) => {
    form.addEventListener("submit", (event) => {
      event.preventDefault();

      const customerName = form.dataset.customer ?? "khách hàng này";
      const confirmation = `Bạn có chắc muốn xóa khách hàng ${customerName}?`;

      if (typeof window.Swal === "undefined") {
        if (window.confirm(confirmation)) {
          form.submit();
        }
        return;
      }

      Swal.fire({
        title: "Xác nhận xóa khách hàng",
        text: `Hồ sơ ${customerName} sẽ được xóa mềm khỏi danh sách.`,
        icon: "warning",
        showCancelButton: true,
        confirmButtonColor: "#dc3545",
        cancelButtonColor: "#64748b",
        confirmButtonText: "Xóa khách hàng",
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

  document.querySelectorAll(".js-customer-code").forEach((input) => {
    input.addEventListener("blur", () => {
      input.value = input.value.trim().toUpperCase();
    });
  });

  document.querySelectorAll(".js-trim-customer-input").forEach((input) => {
    input.addEventListener("blur", () => {
      input.value = input.value.trim();
    });
  });

  const pageSize = document.getElementById("customerPageSize");
  const filterForm = document.getElementById("customerFilterForm");
  pageSize?.addEventListener("change", () => filterForm?.submit());
})();
