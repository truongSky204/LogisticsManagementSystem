(() => {
  "use strict";

  const flashMessage = document.getElementById("transportOrderFlashMessage");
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

  document.querySelectorAll(".js-cancel-order").forEach((form) => {
    form.addEventListener("submit", (event) => {
      event.preventDefault();
      const orderCode = form.dataset.order ?? "đơn vận chuyển này";

      if (!window.Swal) {
        if (window.confirm(`Bạn có chắc muốn hủy đơn ${orderCode}?`)) {
          form.submit();
        }
        return;
      }

      window.Swal.fire({
        title: "Hủy đơn vận chuyển?",
        text: `Đơn “${orderCode}” sẽ chuyển sang trạng thái Đã hủy và không thể khôi phục.`,
        icon: "warning",
        showCancelButton: true,
        confirmButtonColor: "#dc3545",
        cancelButtonColor: "#6c757d",
        confirmButtonText: "Hủy đơn",
        cancelButtonText: "Quay lại",
        reverseButtons: true,
      }).then((result) => {
        if (result.isConfirmed) {
          form.submit();
        }
      });
    });
  });

  document.querySelectorAll(".js-order-code").forEach((input) => {
    input.addEventListener("blur", () => {
      input.value = input.value.trim().toUpperCase();
    });
  });

  document.querySelectorAll(".js-trim-order-input").forEach((input) => {
    input.addEventListener("blur", () => {
      input.value = input.value.trim().replace(/\s+/g, " ");
    });
  });

  const pageSize = document.getElementById("transportOrderPageSize");
  const filterForm = document.getElementById("transportOrderFilterForm");
  pageSize?.addEventListener("change", () => filterForm?.submit());

  const dateFrom = document.getElementById("DateFrom");
  const dateTo = document.getElementById("DateTo");
  const validateDateRange = () => {
    if (dateFrom?.value && dateTo?.value && dateFrom.value > dateTo.value) {
      dateTo.setCustomValidity("Ngày kết thúc phải từ ngày bắt đầu trở đi.");
    } else {
      dateTo?.setCustomValidity("");
    }
  };
  dateFrom?.addEventListener("change", validateDateRange);
  dateTo?.addEventListener("change", validateDateRange);
})();
