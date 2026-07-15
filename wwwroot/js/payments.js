(() => {
  "use strict";

  const flashMessage = document.getElementById("paymentFlashMessage");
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

  document.querySelectorAll(".js-delete-payment").forEach((form) => {
    form.addEventListener("submit", (event) => {
      event.preventDefault();
      const order = form.dataset.order ?? "đơn vận chuyển này";

      if (!window.Swal) {
        if (window.confirm(`Bạn có chắc muốn xóa thanh toán của ${order}?`)) form.submit();
        return;
      }

      window.Swal.fire({
        title: "Xóa hồ sơ thanh toán?",
        text: `Thanh toán của “${order}” sẽ bị xóa và đơn được đưa về trạng thái chưa thanh toán.`,
        icon: "warning",
        showCancelButton: true,
        confirmButtonColor: "#dc3545",
        cancelButtonColor: "#6c757d",
        confirmButtonText: "Xóa thanh toán",
        cancelButtonText: "Hủy",
        reverseButtons: true,
      }).then((result) => {
        if (result.isConfirmed) form.submit();
      });
    });
  });

  const orderSelect = document.getElementById("paymentOrderSelect");
  const customerId = document.getElementById("paymentCustomerId");
  const customerName = document.getElementById("paymentCustomerName");
  const statusSelect = document.getElementById("paymentStatusSelect");
  const statusRank = { Unpaid: 1, PartiallyPaid: 2, Paid: 3 };

  const syncOrderDetails = () => {
    const selectedOrder = orderSelect?.selectedOptions[0];
    if (!selectedOrder) return;

    if (customerId) customerId.value = selectedOrder.dataset.customerId ?? "";
    if (customerName) customerName.value = selectedOrder.dataset.customerName ?? "";

    const currentStatus = selectedOrder.dataset.currentStatus;
    if (
      statusSelect &&
      currentStatus &&
      (statusRank[statusSelect.value] ?? 0) < (statusRank[currentStatus] ?? 0)
    ) {
      statusSelect.value = currentStatus;
    }
  };

  orderSelect?.addEventListener("change", syncOrderDetails);
  syncOrderDetails();

  const pageSize = document.getElementById("paymentPageSize");
  const filterForm = document.getElementById("paymentFilterForm");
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
