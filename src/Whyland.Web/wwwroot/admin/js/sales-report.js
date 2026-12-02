/* =========================================================
 * sales-report.js — Admin Sales Report Jalali date pickers and ApexCharts renderer
 * Dependencies: JalaliDatePicker (jalali-datepicker.js), ApexCharts
 * ========================================================= */
(function (window, document) {
  "use strict";

  //#region Date pickers
  /**
   * Attaches JalaliDatePicker to the custom range fields and syncs ISO values into the form hidden inputs.
   */
  function initDateRangeFilter() {
    var formEl = document.getElementById("salesReportFilterForm");
    var fromDisplay = document.getElementById("salesReportFromDisplay");
    var toDisplay = document.getElementById("salesReportToDisplay");
    var fromIsoInput = document.getElementById("salesReportFromIso");
    var toIsoInput = document.getElementById("salesReportToIso");

    if (!fromDisplay || !toDisplay || typeof window.JalaliDatePicker === "undefined") {
      return;
    }

    var initialFrom = fromDisplay.getAttribute("data-initial-iso") || "";
    var initialTo = toDisplay.getAttribute("data-initial-iso") || "";

    window.JalaliDatePicker.attach(fromDisplay);
    window.JalaliDatePicker.attach(toDisplay);

    if (initialFrom) {
      window.JalaliDatePicker.setValue(fromDisplay, initialFrom);
    }
    if (initialTo) {
      window.JalaliDatePicker.setValue(toDisplay, initialTo);
    }

    if (formEl) {
      formEl.addEventListener("submit", function () {
        if (fromIsoInput) {
          fromIsoInput.value = window.JalaliDatePicker.getValue(fromDisplay) || initialFrom;
        }
        if (toIsoInput) {
          toIsoInput.value = window.JalaliDatePicker.getValue(toDisplay) || initialTo;
        }
      });
    }
  }
  //#endregion

  //#region Revenue timeline chart
  /**
   * Parses JSON array payloads safely from `data-*` attributes.
   *
   * @param {string|null} raw Raw JSON attribute string.
   * @returns {Array} Parsed array or empty list on failure.
   */
  function parseJsonArray(raw) {
    if (!raw) return [];
    try {
      var parsed = JSON.parse(raw);
      return Array.isArray(parsed) ? parsed : [];
    } catch (e) {
      return [];
    }
  }

  /**
   * Renders the ApexCharts dual-series net revenue and coupon discount chart.
   */
  function initSalesChart() {
    var chartEl = document.getElementById("admin-sales-report-chart");
    if (!chartEl || typeof window.ApexCharts === "undefined") {
      return;
    }

    var categories = parseJsonArray(chartEl.getAttribute("data-categories"));
    var revenueSeries = parseJsonArray(chartEl.getAttribute("data-revenue"));
    var discountSeries = parseJsonArray(chartEl.getAttribute("data-discounts"));

    if (!categories.length) {
      chartEl.innerHTML =
        '<div class="d-flex align-items-center justify-content-center h-100 text-muted fs-6">داده‌ای برای نمایش نمودار در این بازه وجود ندارد.</div>';
      return;
    }

    var options = {
      series: [
        {
          name: "فروش خالص",
          data: revenueSeries
        },
        {
          name: "تخفیف کوپن",
          data: discountSeries
        }
      ],
      chart: {
        type: "area",
        height: 320,
        toolbar: { show: false }
      },
      stroke: {
        curve: "smooth",
        width: 3
      },
      fill: {
        type: "gradient",
        gradient: {
          opacityFrom: 0.32,
          opacityTo: 0.04
        }
      },
      dataLabels: { enabled: false },
      xaxis: {
        categories: categories,
        labels: {
          style: { fontFamily: "inherit" }
        }
      },
      yaxis: {
        labels: {
          formatter: function (value) {
            return new Intl.NumberFormat("fa-IR", { notation: "compact" }).format(value);
          }
        }
      },
      tooltip: {
        y: {
          formatter: function (value) {
            return new Intl.NumberFormat("fa-IR").format(value) + " تومان";
          }
        }
      },
      grid: {
        borderColor: "#E4E6EF",
        strokeDashArray: 4
      },
      colors: ["#17C653", "#F6C000"],
      legend: {
        position: "top",
        horizontalAlign: "left"
      }
    };

    var chart = new window.ApexCharts(chartEl, options);
    chart.render();
  }
  //#endregion

  //#region Bootstrap
  /**
   * Initializes date filter pickers and chart widgets once DOM is ready.
   */
  function initSalesReport() {
    initDateRangeFilter();
    initSalesChart();
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", initSalesReport);
  } else {
    initSalesReport();
  }
  //#endregion
})(window, document);
