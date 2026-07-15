(() => {
  "use strict";

  const flashMessage = document.getElementById("fuelFlashMessage");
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

  document.querySelectorAll(".js-delete-fuel").forEach((form) => {
    form.addEventListener("submit", (event) => {
      event.preventDefault();
      const transaction = form.dataset.transaction ?? "giao dịch này";

      if (!window.Swal) {
        if (window.confirm(`Bạn có chắc muốn xóa ${transaction}?`)) form.submit();
        return;
      }

      window.Swal.fire({
        title: "Xóa giao dịch nhiên liệu?",
        text: `Giao dịch ${transaction} sẽ không còn hiển thị trong hệ thống.`,
        icon: "warning",
        showCancelButton: true,
        confirmButtonColor: "#dc3545",
        cancelButtonColor: "#6c757d",
        confirmButtonText: "Xóa giao dịch",
        cancelButtonText: "Hủy",
        reverseButtons: true,
      }).then((result) => {
        if (result.isConfirmed) form.submit();
      });
    });
  });

  const liters = document.getElementById("Liters");
  const unitPrice = document.getElementById("UnitPrice");
  const totalPreview = document.getElementById("fuelTotalPreview");
  const numberFormatter = new Intl.NumberFormat("vi-VN", {
    maximumFractionDigits: 0,
  });

  const updateTotal = () => {
    if (!totalPreview) return;
    const total = Number.parseFloat(liters?.value || "0") *
      Number.parseFloat(unitPrice?.value || "0");
    const displayValue = Number.isFinite(total) && total > 0 ? total : 0;
    const strong = totalPreview.querySelector("strong");
    if (strong) strong.textContent = `${numberFormatter.format(displayValue)} ₫`;
  };

  liters?.addEventListener("input", updateTotal);
  unitPrice?.addEventListener("input", updateTotal);

  const pageSize = document.getElementById("fuelPageSize");
  const filterForm = document.getElementById("fuelFilterForm");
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
