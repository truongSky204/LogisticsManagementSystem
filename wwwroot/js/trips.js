(() => {
    "use strict";

    const flashMessage = document.getElementById("tripFlashMessage");
    if (flashMessage && window.toastr) {
        window.toastr.options = {
            closeButton: true,
            progressBar: true,
            positionClass: "toast-top-right",
            timeOut: 3500
        };

        const type = flashMessage.dataset.type === "success" ? "success" : "error";
        window.toastr[type](flashMessage.dataset.message || flashMessage.textContent.trim());
        flashMessage.classList.add("d-none");
    }

    const pageSize = document.getElementById("tripPageSize");
    pageSize?.addEventListener("change", () => {
        document.getElementById("tripFilterForm")?.requestSubmit();
    });

    const orderSelect = document.getElementById("tripOrderSelect");
    const vehicleId = document.getElementById("tripVehicleId");
    const vehicleName = document.getElementById("tripVehicleName");
    const driverId = document.getElementById("tripDriverId");
    const driverName = document.getElementById("tripDriverName");

    const updateAssignment = () => {
        const option = orderSelect?.selectedOptions[0];
        if (!option?.value) {
            if (vehicleId) vehicleId.value = "";
            if (vehicleName) vehicleName.value = "";
            if (driverId) driverId.value = "";
            if (driverName) driverName.value = "";
            return;
        }

        if (vehicleId) vehicleId.value = option.dataset.vehicleId || "";
        if (vehicleName) vehicleName.value = option.dataset.vehicleName || "";
        if (driverId) driverId.value = option.dataset.driverId || "";
        if (driverName) driverName.value = option.dataset.driverName || "";
    };

    orderSelect?.addEventListener("change", updateAssignment);
    if (orderSelect?.value) updateAssignment();

    document.querySelectorAll(".js-trip-code").forEach((input) => {
        input.addEventListener("blur", () => {
            input.value = input.value.trim().toUpperCase();
        });
    });

    document.querySelectorAll(".js-trip-status-form").forEach((form) => {
        form.addEventListener("submit", async (event) => {
            if (form.dataset.confirmed === "true" || !window.Swal) return;

            event.preventDefault();
            const action = form.dataset.action || "cập nhật";
            const trip = form.dataset.trip || "chuyến này";
            const isCancel = action === "hủy";
            const result = await window.Swal.fire({
                title: `${action.charAt(0).toUpperCase()}${action.slice(1)} chuyến?`,
                text: `Bạn có chắc muốn ${action} ${trip}?`,
                icon: isCancel ? "warning" : "question",
                showCancelButton: true,
                confirmButtonColor: isCancel ? "#dc3545" : "#0d6efd",
                cancelButtonColor: "#6c757d",
                confirmButtonText: isCancel ? "Hủy chuyến" : "Xác nhận",
                cancelButtonText: "Quay lại"
            });

            if (result.isConfirmed) {
                form.dataset.confirmed = "true";
                form.requestSubmit();
            }
        });
    });

    const filterForm = document.getElementById("tripFilterForm");
    filterForm?.addEventListener("submit", (event) => {
        const from = filterForm.querySelector("[name='DateFrom']")?.value;
        const to = filterForm.querySelector("[name='DateTo']")?.value;
        if (from && to && from > to) {
            event.preventDefault();
            if (window.toastr) {
                window.toastr.error("Ngày bắt đầu không được lớn hơn ngày kết thúc.");
            }
        }
    });
})();
