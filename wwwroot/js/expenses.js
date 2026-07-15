(() => {
  "use strict";

  const flashMessage = document.getElementById("expenseFlashMessage");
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

  document.querySelectorAll(".js-delete-expense").forEach((form) => {
    form.addEventListener("submit", (event) => {
      event.preventDefault();
      const expense = form.dataset.expense ?? "khoản chi này";

      if (!window.Swal) {
        if (window.confirm(`Bạn có chắc muốn xóa ${expense}?`)) form.submit();
        return;
      }

      window.Swal.fire({
        title: "Xóa khoản chi phí?",
        text: `${expense} sẽ không còn hiển thị trong danh sách.`,
        icon: "warning",
        showCancelButton: true,
        confirmButtonColor: "#dc3545",
        cancelButtonColor: "#6c757d",
        confirmButtonText: "Xóa chi phí",
        cancelButtonText: "Hủy",
        reverseButtons: true,
      }).then((result) => {
        if (result.isConfirmed) form.submit();
      });
    });
  });

  document.querySelectorAll(".js-trim-expense-input").forEach((input) => {
    input.addEventListener("blur", () => {
      input.value = input.value.trim().replace(/\s+/g, " ");
    });
  });

  const tripSelect = document.getElementById("expenseTripSelect");
  const vehicleSelect = document.getElementById("expenseVehicleSelect");
  const vehicleHelp = document.getElementById("expenseVehicleHelp");

  const syncVehicleFromTrip = () => {
    if (!tripSelect || !vehicleSelect) return;
    const selectedTrip = tripSelect.selectedOptions[0];
    const vehicleId = selectedTrip?.dataset.vehicleId;
    const vehicleName = selectedTrip?.dataset.vehicleName;
    const hasTrip = Boolean(tripSelect.value && vehicleId);

    if (hasTrip) vehicleSelect.value = vehicleId;
    vehicleSelect.classList.toggle("is-trip-linked", hasTrip);
    vehicleSelect.setAttribute("aria-readonly", hasTrip ? "true" : "false");
    if (vehicleHelp) {
      vehicleHelp.textContent = hasTrip
        ? `Phương tiện được lấy từ chuyến: ${vehicleName ?? "xe đã phân công"}.`
        : "Có thể chọn xe trực tiếp khi chi phí không thuộc chuyến cụ thể.";
    }
  };

  tripSelect?.addEventListener("change", syncVehicleFromTrip);
  vehicleSelect?.addEventListener("mousedown", (event) => {
    if (tripSelect?.value) event.preventDefault();
  });
  vehicleSelect?.addEventListener("keydown", (event) => {
    if (tripSelect?.value) event.preventDefault();
  });
  syncVehicleFromTrip();

  const pageSize = document.getElementById("expensePageSize");
  const filterForm = document.getElementById("expenseFilterForm");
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
