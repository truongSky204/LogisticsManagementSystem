(() => {
  "use strict";

  const flashMessage = document.getElementById("warehouseFlashMessage");
  if (flashMessage && window.toastr) {
    const type = flashMessage.dataset.type === "error" ? "error" : "success";
    const message = flashMessage.dataset.message ?? "";

    window.toastr.options = {
      closeButton: true,
      progressBar: true,
      positionClass: "toast-top-right",
      timeOut: 4000,
    };
    window.toastr[type](message);
    flashMessage.remove();
  }

  document.querySelectorAll(".js-delete-warehouse").forEach((form) => {
    form.addEventListener("submit", (event) => {
      event.preventDefault();
      const warehouseName = form.dataset.warehouse ?? "kho hàng này";

      if (!window.Swal) {
        if (window.confirm(`Bạn có chắc muốn xóa ${warehouseName}?`)) {
          form.submit();
        }
        return;
      }

      window.Swal.fire({
        title: "Xóa kho hàng?",
        text: `Kho “${warehouseName}” sẽ không còn xuất hiện trong hệ thống.`,
        icon: "warning",
        showCancelButton: true,
        confirmButtonColor: "#dc3545",
        cancelButtonColor: "#6c757d",
        confirmButtonText: "Xóa kho",
        cancelButtonText: "Hủy",
        reverseButtons: true,
      }).then((result) => {
        if (result.isConfirmed) {
          form.submit();
        }
      });
    });
  });

  document.querySelectorAll(".js-trim-warehouse-input").forEach((input) => {
    input.addEventListener("blur", () => {
      input.value = input.value.trim().replace(/\s+/g, " ");
    });
  });

  const pageSize = document.getElementById("warehousePageSize");
  const filterForm = document.getElementById("warehouseFilterForm");
  pageSize?.addEventListener("change", () => filterForm?.submit());
})();
