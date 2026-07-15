(() => {
  "use strict";

  const flashMessage = document.getElementById("routeFlashMessage");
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

  document.querySelectorAll(".js-delete-route").forEach((form) => {
    form.addEventListener("submit", (event) => {
      event.preventDefault();
      const routeName = form.dataset.route ?? "tuyến đường này";

      if (!window.Swal) {
        if (window.confirm(`Bạn có chắc muốn xóa ${routeName}?`)) {
          form.submit();
        }
        return;
      }

      window.Swal.fire({
        title: "Xóa tuyến đường?",
        text: `Tuyến ${routeName} sẽ không còn xuất hiện trong hệ thống.`,
        icon: "warning",
        showCancelButton: true,
        confirmButtonColor: "#dc3545",
        cancelButtonColor: "#6c757d",
        confirmButtonText: "Xóa tuyến",
        cancelButtonText: "Hủy",
        reverseButtons: true,
      }).then((result) => {
        if (result.isConfirmed) {
          form.submit();
        }
      });
    });
  });

  document.querySelectorAll(".js-trim-route-input").forEach((input) => {
    input.addEventListener("blur", () => {
      input.value = input.value.trim().replace(/\s+/g, " ");
    });
  });

  const pageSize = document.getElementById("routePageSize");
  const filterForm = document.getElementById("routeFilterForm");
  pageSize?.addEventListener("change", () => filterForm?.submit());
})();
