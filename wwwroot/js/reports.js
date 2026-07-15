(() => {
  "use strict";

  const flashMessage = document.getElementById("reportFlashMessage");
  if (flashMessage && window.toastr) {
    window.toastr.options = {
      closeButton: true,
      progressBar: true,
      positionClass: "toast-top-right",
      timeOut: 4000,
    };
    window.toastr.error(flashMessage.dataset.message ?? "Không thể xuất báo cáo.");
    flashMessage.remove();
  }

  const filterForm = document.getElementById("reportFilterForm");
  filterForm?.addEventListener("submit", (event) => {
    const from = document.getElementById("reportDateFrom")?.value;
    const to = document.getElementById("reportDateTo")?.value;
    if (from && to && from > to) {
      event.preventDefault();
      window.toastr?.error("Ngày bắt đầu không được lớn hơn ngày kết thúc.");
    }
  });

  const dataElement = document.getElementById("reportChartData");
  if (!dataElement) return;

  let reportData;
  try {
    reportData = JSON.parse(dataElement.textContent);
  } catch {
    return;
  }

  if (typeof window.Chart === "undefined") {
    document.querySelectorAll(".reports-chart-wrap").forEach((element) => {
      element.classList.add("reports-chart-load-error");
    });
    return;
  }

  const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  const gridColor = "rgba(226, 232, 240, 0.75)";
  const textColor = "#7a8698";
  const expenseColors = ["#3b6fd8", "#e49a37", "#8b62cc"];
  const paymentColors = ["#dc5d62", "#e5a13d", "#25a575"];
  const formatNumber = (value) => new Intl.NumberFormat("vi-VN").format(value);

  Chart.defaults.font.family = '"Segoe UI", Roboto, Arial, sans-serif';
  Chart.defaults.color = textColor;
  Chart.defaults.animation.duration = reducedMotion ? 0 : 650;
  Chart.defaults.plugins.legend.display = false;
  Chart.defaults.plugins.tooltip.backgroundColor = "#14213d";
  Chart.defaults.plugins.tooltip.padding = 10;
  Chart.defaults.plugins.tooltip.cornerRadius = 8;

  const financialCanvas = document.getElementById("reportFinancialChart");
  if (financialCanvas) {
    new Chart(financialCanvas, {
      type: "line",
      data: {
        labels: reportData.financial.map((item) => item.label),
        datasets: [
          {
            label: "Doanh thu",
            data: reportData.financial.map((item) => Number(item.revenue) / 1000000),
            borderColor: "#2f6bcc",
            backgroundColor: "rgba(47, 107, 204, .12)",
            borderWidth: 2.5,
            tension: 0.35,
            fill: true,
          },
          {
            label: "Chi phí",
            data: reportData.financial.map((item) => Number(item.cost) / 1000000),
            borderColor: "#dc6266",
            backgroundColor: "rgba(220, 98, 102, .08)",
            borderWidth: 2.5,
            tension: 0.35,
            fill: true,
          },
        ],
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        interaction: { intersect: false, mode: "index" },
        plugins: {
          legend: { display: true, position: "top", align: "end" },
          tooltip: {
            callbacks: {
              label: (context) => ` ${context.dataset.label}: ${formatNumber(context.parsed.y)} triệu đồng`,
            },
          },
        },
        scales: {
          x: { grid: { display: false }, border: { display: false } },
          y: {
            beginAtZero: true,
            grid: { color: gridColor, drawTicks: false },
            border: { display: false },
            ticks: { padding: 8, callback: (value) => formatNumber(value) },
          },
        },
      },
    });
  }

  createDoughnutChart(
    "reportExpenseChart",
    "reportExpenseLegend",
    reportData.expenses,
    expenseColors,
    (value) => `${formatNumber(value)} ₫`,
  );
  createDoughnutChart(
    "reportPaymentChart",
    "reportPaymentLegend",
    reportData.payments,
    paymentColors,
    (value) => `${formatNumber(value)} đơn`,
  );
  createRankingChart("reportVehicleChart", reportData.vehicles, "#3c72ca");
  createRankingChart("reportDriverChart", reportData.drivers, "#7859bd");

  function createDoughnutChart(canvasId, legendId, items, colors, formatter) {
    const canvas = document.getElementById(canvasId);
    if (!canvas) return;

    new Chart(canvas, {
      type: "doughnut",
      data: {
        labels: items.map((item) => item.label),
        datasets: [{
          data: items.map((item) => Number(item.value)),
          backgroundColor: colors,
          borderColor: "#ffffff",
          borderWidth: 4,
          hoverOffset: 3,
        }],
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        cutout: "68%",
        plugins: {
          tooltip: { callbacks: { label: (context) => ` ${context.label}: ${formatter(context.parsed)}` } },
        },
      },
    });

    const legend = document.getElementById(legendId);
    legend?.replaceChildren(...items.map((item, index) => {
      const row = document.createElement("div");
      row.className = "reports-legend-item";
      const dot = document.createElement("i");
      dot.style.backgroundColor = colors[index % colors.length];
      const label = document.createElement("span");
      label.textContent = item.label;
      const value = document.createElement("strong");
      value.textContent = formatter(Number(item.value));
      row.append(dot, label, value);
      return row;
    }));
  }

  function createRankingChart(canvasId, items, color) {
    const canvas = document.getElementById(canvasId);
    if (!canvas) return;

    new Chart(canvas, {
      type: "bar",
      data: {
        labels: items.map((item) => item.label),
        datasets: [{
          data: items.map((item) => Number(item.value)),
          backgroundColor: color,
          borderRadius: 6,
          borderSkipped: false,
          maxBarThickness: 17,
        }],
      },
      options: {
        indexAxis: "y",
        responsive: true,
        maintainAspectRatio: false,
        plugins: {
          tooltip: { callbacks: { label: (context) => ` ${formatNumber(context.parsed.x)} chuyến hoàn thành` } },
        },
        scales: {
          x: {
            beginAtZero: true,
            grid: { color: gridColor, drawTicks: false },
            border: { display: false },
            ticks: { precision: 0, padding: 7 },
          },
          y: {
            grid: { display: false },
            border: { display: false },
            ticks: { autoSkip: false, font: { size: 9 } },
          },
        },
      },
    });
  }
})();
