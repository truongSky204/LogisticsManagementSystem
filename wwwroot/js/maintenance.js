(() => {
  "use strict";

  const flashMessage = document.getElementById("maintenanceFlashMessage");
  if (flashMessage && window.toastr) {
    const type = flashMessage.dataset.type === "error" ? "error" : "success";
    window.toastr.options = {
      closeButton: true,
      progressBar: true,
      positionClass: "toast-top-right",
      timeOut: 4000,
    };
    window.toastr[type](flashMessage.dataset.message ?? "");
    flashMessage.remove();
  }

  document.querySelectorAll(".js-delete-maintenance").forEach((form) => {
    form.addEventListener("submit", (event) => {
      event.preventDefault();
      const maintenance = form.dataset.maintenance ?? "bản ghi này";
      const vehicle = form.dataset.vehicle ?? "phương tiện";

      if (!window.Swal) {
        if (window.confirm(`Bạn có chắc muốn xóa ${maintenance}?`)) form.submit();
        return;
      }

      window.Swal.fire({
        title: "Xóa bản ghi bảo trì?",
        text: `“${maintenance}” của ${vehicle} sẽ không còn hiển thị.`,
        icon: "warning",
        showCancelButton: true,
        confirmButtonColor: "#dc3545",
        cancelButtonColor: "#6c757d",
        confirmButtonText: "Xóa bản ghi",
        cancelButtonText: "Hủy",
        reverseButtons: true,
      }).then((result) => {
        if (result.isConfirmed) form.submit();
      });
    });
  });

  document.querySelectorAll(".js-trim-maintenance-input").forEach((input) => {
    input.addEventListener("blur", () => {
      input.value = input.value.trim().replace(/\s+/g, " ");
    });
  });

  const pageSize = document.getElementById("maintenancePageSize");
  const filterForm = document.getElementById("maintenanceFilterForm");
  pageSize?.addEventListener("change", () => filterForm?.requestSubmit());

  filterForm?.addEventListener("submit", (event) => {
    const from = filterForm.querySelector("[name='DateFrom']")?.value;
    const to = filterForm.querySelector("[name='DateTo']")?.value;
    if (from && to && from > to) {
      event.preventDefault();
      window.toastr?.error("Ngày bắt đầu không được lớn hơn ngày kết thúc.");
    }
  });
})();
