(() => {
  "use strict";

  const flashMessage = document.getElementById("vehicleFlashMessage");
  if (flashMessage?.dataset.message && typeof window.toastr !== "undefined") {
    toastr.options = {
      closeButton: true,
      progressBar: true,
      newestOnTop: true,
      positionClass: "toast-top-right",
      timeOut: 3500
    };

    const type = flashMessage.dataset.type === "error" ? "error" : "success";
    toastr[type](flashMessage.dataset.message);
    flashMessage.remove();
  }

  document.querySelectorAll(".js-delete-vehicle").forEach((form) => {
    form.addEventListener("submit", (event) => {
      event.preventDefault();
      const vehicleName = form.dataset.vehicle ?? "phương tiện này";

      if (typeof window.Swal === "undefined") {
        if (window.confirm("Bạn có chắc muốn xóa " + vehicleName + "?")) {
          form.submit();
        }
        return;
      }

      Swal.fire({
        title: "Xác nhận xóa phương tiện",
        text: "Phương tiện " + vehicleName + " sẽ được xóa mềm khỏi danh sách.",
        icon: "warning",
        showCancelButton: true,
        confirmButtonColor: "#dc3545",
        cancelButtonColor: "#64748b",
        confirmButtonText: "Xóa phương tiện",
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

  document.querySelectorAll(".js-license-plate").forEach((input) => {
    input.addEventListener("blur", () => {
      input.value = input.value.trim().toUpperCase().replace(/\s+/g, " ");
    });
  });

  const pageSize = document.getElementById("vehiclePageSize");
  const filterForm = document.getElementById("vehicleFilterForm");
  pageSize?.addEventListener("change", () => filterForm?.submit());
})();
