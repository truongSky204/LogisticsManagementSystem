(() => {
  "use strict";

  const dataElement = document.getElementById("dashboardChartData");

  if (!dataElement) {
    return;
  }

  let dashboardData;

  try {
    dashboardData = JSON.parse(dataElement.textContent);
  } catch {
    return;
  }

  const showChartLoadError = () => {
    document.querySelectorAll(".chart-wrap").forEach((element) => {
      element.classList.add("chart-load-error");
    });
  };

  if (typeof window.Chart === "undefined") {
    showChartLoadError();
    return;
  }

  const reducedMotion = window.matchMedia("(prefers-reduced-motion: reduce)").matches;
  const chartFont = '"Segoe UI", Roboto, "Helvetica Neue", Arial, sans-serif';
  const gridColor = "rgba(226, 232, 240, 0.72)";
  const labelColor = "#8490a3";
  const primaryColors = [
    "#e49735",
    "#3b6fd8",
    "#8492a6",
    "#33a3bd",
    "#277bc0",
    "#21a579",
    "#d65c60",
  ];
  const utilizationColors = ["#2f6bcc", "#26a77b", "#e7a33f", "#8a94a6"];

  Chart.defaults.font.family = chartFont;
  Chart.defaults.color = labelColor;
  Chart.defaults.animation.duration = reducedMotion ? 0 : 700;
  Chart.defaults.plugins.legend.display = false;
  Chart.defaults.plugins.tooltip.backgroundColor = "#14213d";
  Chart.defaults.plugins.tooltip.padding = 10;
  Chart.defaults.plugins.tooltip.cornerRadius = 8;
  Chart.defaults.plugins.tooltip.titleFont = { size: 11, weight: "600" };
  Chart.defaults.plugins.tooltip.bodyFont = { size: 11 };

  const labelsOf = (items) => items.map((item) => item.label);
  const valuesOf = (items) => items.map((item) => Number(item.value));
  const formatNumber = (value) => new Intl.NumberFormat("vi-VN").format(value);

  const revenueCanvas = document.getElementById("revenueChart");
  if (revenueCanvas) {
    const context = revenueCanvas.getContext("2d");
    const gradient = context.createLinearGradient(0, 0, 0, 260);
    gradient.addColorStop(0, "rgba(47, 107, 204, 0.26)");
    gradient.addColorStop(1, "rgba(47, 107, 204, 0.01)");

    new Chart(context, {
      type: "line",
      data: {
        labels: labelsOf(dashboardData.revenue),
        datasets: [
          {
            data: valuesOf(dashboardData.revenue),
            borderColor: "#2f6bcc",
            backgroundColor: gradient,
            borderWidth: 2.5,
            pointRadius: 3.5,
            pointHoverRadius: 5,
            pointBackgroundColor: "#ffffff",
            pointBorderColor: "#2f6bcc",
            pointBorderWidth: 2,
            tension: 0.38,
            fill: true
          }
        ]
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        interaction: { intersect: false, mode: "index" },
        plugins: {
          tooltip: {
            callbacks: {
              label: (context) => " Doanh thu: " + formatNumber(context.parsed.y) + " triệu đồng"
            }
          }
        },
        scales: {
          x: {
            grid: { display: false },
            border: { display: false },
            ticks: { font: { size: 10 }, padding: 8 }
          },
          y: {
            beginAtZero: true,
            grid: { color: gridColor, drawTicks: false },
            border: { display: false },
            ticks: {
              stepSize: 1000,
              padding: 10,
              font: { size: 10 },
              callback: (value) => value === 0 ? "0" : (value / 1000) + " tỷ"
            }
          }
        }
      }
    });
  }

  const orderStatusCanvas = document.getElementById("orderStatusChart");
  if (orderStatusCanvas) {
    new Chart(orderStatusCanvas, {
      type: "doughnut",
      data: {
        labels: labelsOf(dashboardData.orderStatus),
        datasets: [
          {
            data: valuesOf(dashboardData.orderStatus),
            backgroundColor: primaryColors,
            borderColor: "#ffffff",
            borderWidth: 4,
            hoverOffset: 3
          }
        ]
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        cutout: "72%",
        plugins: {
          tooltip: {
            callbacks: {
              label: (context) => " " + context.label + ": " + formatNumber(context.parsed) + " đơn"
            }
          }
        }
      }
    });

    renderLegend("orderStatusLegend", dashboardData.orderStatus, primaryColors, "");
  }

  const operatingCostCanvas = document.getElementById("operatingCostChart");
  if (operatingCostCanvas) {
    new Chart(operatingCostCanvas, {
      type: "bar",
      data: {
        labels: labelsOf(dashboardData.operatingCost),
        datasets: [
          {
            data: valuesOf(dashboardData.operatingCost),
            backgroundColor: ["#315fc0", "#4779d4", "#6d96df", "#93b3e9", "#bed0ef"],
            borderRadius: 7,
            borderSkipped: false,
            maxBarThickness: 36
          }
        ]
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        plugins: {
          tooltip: {
            callbacks: {
              label: (context) => " " + formatNumber(context.parsed.y) + " triệu đồng"
            }
          }
        },
        scales: {
          x: {
            grid: { display: false },
            border: { display: false },
            ticks: { font: { size: 9 }, maxRotation: 0, autoSkip: false }
          },
          y: {
            beginAtZero: true,
            grid: { color: gridColor, drawTicks: false },
            border: { display: false },
            ticks: { padding: 8, font: { size: 9 }, callback: (value) => formatNumber(value) }
          }
        }
      }
    });
  }

  const utilizationCanvas = document.getElementById("vehicleUtilizationChart");
  if (utilizationCanvas) {
    new Chart(utilizationCanvas, {
      type: "doughnut",
      data: {
        labels: labelsOf(dashboardData.vehicleUtilization),
        datasets: [
          {
            data: valuesOf(dashboardData.vehicleUtilization),
            backgroundColor: utilizationColors,
            borderWidth: 0,
            hoverOffset: 3
          }
        ]
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        cutout: "72%",
        rotation: -110,
        circumference: 220,
        plugins: {
          tooltip: {
            callbacks: {
              label: (context) => " " + context.label + ": " + context.parsed.toLocaleString("vi-VN") + "%"
            }
          }
        }
      }
    });

    renderLegend(
      "vehicleUtilizationLegend",
      dashboardData.vehicleUtilization,
      utilizationColors,
      "%"
    );
  }

  const topRouteCanvas = document.getElementById("topRouteChart");
  if (topRouteCanvas) {
    new Chart(topRouteCanvas, {
      type: "bar",
      data: {
        labels: labelsOf(dashboardData.topRoutes),
        datasets: [
          {
            data: valuesOf(dashboardData.topRoutes),
            backgroundColor: "#3a6dcc",
            borderRadius: 7,
            borderSkipped: false,
            maxBarThickness: 18
          }
        ]
      },
      options: {
        indexAxis: "y",
        responsive: true,
        maintainAspectRatio: false,
        layout: { padding: { right: 8 } },
        plugins: {
          tooltip: {
            callbacks: {
              label: (context) => " " + formatNumber(context.parsed.x) + " chuyến"
            }
          }
        },
        scales: {
          x: {
            beginAtZero: true,
            grid: { color: gridColor, drawTicks: false },
            border: { display: false },
            ticks: { stepSize: 20, padding: 8, font: { size: 9 } }
          },
          y: {
            grid: { display: false },
            border: { display: false },
            ticks: { color: "#5d687c", font: { size: 9 }, autoSkip: false }
          }
        }
      }
    });
  }

  function renderLegend(elementId, items, colors, suffix) {
    const legend = document.getElementById(elementId);
    if (!legend) {
      return;
    }

    legend.replaceChildren(
      ...items.map((item, index) => {
        const wrapper = document.createElement("div");
        wrapper.className = "legend-item";

        const dot = document.createElement("span");
        dot.className = "legend-dot";
        dot.style.backgroundColor = colors[index % colors.length];

        const label = document.createElement("span");
        label.textContent = item.label;

        const value = document.createElement("strong");
        value.textContent = formatNumber(item.value) + suffix;

        wrapper.append(dot, label, value);
        return wrapper;
      })
    );
  }

  const searchInput = document.getElementById("orderSearch");
  const statusFilter = document.getElementById("orderStatusFilter");
  const orderRows = Array.from(document.querySelectorAll("#recentOrdersBody tr"));
  const resultCount = document.getElementById("orderResultCount");
  const emptyState = document.getElementById("emptyOrders");
  const table = document.querySelector(".dashboard-table");

  const filterOrders = () => {
    const searchTerm = searchInput?.value.trim().toLocaleLowerCase("vi-VN") ?? "";
    const selectedStatus = statusFilter?.value ?? "";
    let visibleCount = 0;

    orderRows.forEach((row) => {
      const searchableText = row.dataset.orderSearch ?? "";
      const status = row.dataset.orderStatus ?? "";
      const visible =
        searchableText.includes(searchTerm) &&
        (selectedStatus === "" || status === selectedStatus);

      row.classList.toggle("d-none", !visible);
      visibleCount += visible ? 1 : 0;
    });

    if (resultCount) {
      resultCount.textContent = visibleCount.toString();
    }

    emptyState?.classList.toggle("d-none", visibleCount !== 0);
    table?.classList.toggle("d-none", visibleCount === 0);
  };

  searchInput?.addEventListener("input", filterOrders);
  statusFilter?.addEventListener("change", filterOrders);
  filterOrders();
})();
