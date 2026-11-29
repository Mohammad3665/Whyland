//#region Coupons Page Scripts
/**
 * Admin «کدهای تخفیف» page (sections 9.1–9.3 of the UI/UX doc): the coupon table with create/edit
 * modal, enable/disable toggle and soft-delete confirmation.
 * Wired to the Razor Page handlers:
 *   GET  ?handler=Rows   → JSON rows (draw / recordsTotal / data) with the derived status
 *   POST ?handler=Create → form-encoded create
 *   POST ?handler=Update → form-encoded update (id)
 *   POST ?handler=Toggle → form-encoded { id, isActive }
 *   POST ?handler=Delete → form-encoded delete (id, soft delete)
 * POSTs carry the antiforgery token rendered by @Html.AntiForgeryToken().
 */

var page;          // shared CRUD page controller (created after the first row load)
var rowsById = {}; // the rows of the last load, so edit/delete open without a lookup

//#region Derived Status (9.1: Active / Scheduled / Expired / Exhausted / Inactive)
/**
 * The status badges. The value itself is computed by the database from the same clock the checkout
 * reads, so a coupon is never shown as usable while the checkout refuses it.
 */
var STATUS_BADGE = {
  Active: '<span class="badge badge-light-success">فعال</span>',
  Scheduled: '<span class="badge badge-light-primary">زمان‌بندی‌شده</span>',
  Expired: '<span class="badge badge-light-dark">منقضی</span>',
  Exhausted: '<span class="badge badge-light-warning">اتمام سهمیه</span>',
  Inactive: '<span class="badge badge-light-secondary">غیرفعال</span>',
};

/** CouponType as the server stores it → the label and the name the form select uses. */
var COUPON_TYPE = {
  0: { label: "درصدی", name: "Percentage" },
  1: { label: "مبلغ ثابت", name: "FixedAmount" },
};
//#endregion

//#region Formatting Helpers
/** A coupon date (UTC instant) as the day the operator picked, in the Persian calendar. */
function faCouponDate(value) {
  if (!value) return "";
  // The server stores the first/last instant of the chosen day in UTC; reading the date part of the
  // ISO text keeps that day instead of letting the browser's time zone shift it.
  var parts = String(value).slice(0, 10).split("-");
  if (parts.length !== 3) return "";
  return new Date(Number(parts[0]), Number(parts[1]) - 1, Number(parts[2])).toLocaleDateString("fa-IR");
}

/** The value of a date input (yyyy-MM-dd) for the given coupon date. */
function dateInputValue(value) {
  return value ? String(value).slice(0, 10) : "";
}

/** A money amount with thousands separators and the currency name. */
function toman(amount) {
  if (amount === null || amount === undefined) return "—";
  return Number(amount).toLocaleString("en-US") + " تومان";
}
//#endregion

//#region Server Connectivity (Razor Page handlers)
/** Reads the antiforgery token rendered by @Html.AntiForgeryToken(). */
function csrfToken() {
  return $('input[name="__RequestVerificationToken"]').val();
}

/**
 * Sends a form-encoded POST to one page handler and adapts the flat {isSuccess, message} envelope to
 * the AdminCrud contract: resolves only when isSuccess is true, otherwise rejects with {responseJSON}
 * so the shared module can surface the server message.
 */
function postHandler(handler, data) {
  var dfd = $.Deferred();
  $.post({
    url: location.pathname + "?handler=" + handler,
    data: data,
    headers: { RequestVerificationToken: csrfToken() },
  })
    .done(function (res) {
      if (res && res.isSuccess) dfd.resolve(res);
      else dfd.reject({ responseJSON: res });
    })
    .fail(function (xhr) {
      dfd.reject(xhr);
    });
  return dfd.promise();
}

/** Saves the create/edit modal through ?handler=Create / ?handler=Update. */
function saveCoupon(data, mode) {
  return postHandler(mode === "create" ? "Create" : "Update", data).done(refreshRows);
}

/** Soft-deletes a coupon by id through ?handler=Delete. */
function deleteCoupon(id) {
  return postHandler("Delete", { id: id }).done(refreshRows);
}
//#endregion

//#region Row Rendering
/** Builds one <tr> in the shape the table's header declares. */
function buildCouponRow(coupon) {
  var type = COUPON_TYPE[coupon.type] || { label: "—" };
  var $row = $("<tr></tr>")
    .attr("data-id", coupon.id)
    .attr("data-status", coupon.status)
    .attr("data-active", coupon.isActive ? "true" : "false");

  $row.append($("<td>").append($('<span class="text-gray-800 fw-bold" dir="ltr">').text(coupon.code)));
  $row.append($("<td>").append($('<span class="badge badge-light-info">').text(type.label)));
  $row.append(
    $("<td>").append(
      $('<span class="text-gray-800 fw-bold" dir="ltr">').text(
        coupon.type === 0 ? coupon.value + "%" : toman(coupon.value),
      ),
    ),
  );
  $row.append(
    $("<td>").append(
      coupon.minOrderAmount
        ? $('<span class="text-gray-700 nowrap-cell">').text(toman(coupon.minOrderAmount))
        : $('<span class="text-muted">').text("—"),
    ),
  );
  $row.append(
    $("<td>").append(
      $('<span class="text-gray-800 fw-bold">').text(coupon.usedCount),
      $('<span class="text-muted fs-8">').text(coupon.usageLimit ? " / " + coupon.usageLimit : " / نامحدود"),
    ),
  );
  $row.append($("<td>").append($('<span class="text-gray-600 fs-7">').text(faCouponDate(coupon.startDate))));
  $row.append($("<td>").append($('<span class="text-gray-600 fs-7">').text(faCouponDate(coupon.endDate))));
  $row.append($("<td>").html(STATUS_BADGE[coupon.status] || '<span class="text-muted">—</span>'));

  var $edit = $(
    '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-primary me-1" title="ویرایش">',
  ).append('<i class="ki-duotone ki-pencil fs-2"><span class="path1"></span><span class="path2"></span></i>');
  $edit.on("click", function () {
    openEditModal(coupon.id);
  });

  var $toggle = $(
    '<button type="button" class="btn btn-sm btn-icon btn-bg-light me-1 ' +
      (coupon.isActive ? "btn-active-color-warning" : "btn-active-color-success") +
      '" title="' +
      (coupon.isActive ? "غیرفعال‌سازی" : "فعال‌سازی") +
      '">',
  ).append(
    coupon.isActive
      ? '<i class="ki-duotone ki-toggle-off fs-2"><span class="path1"></span><span class="path2"></span></i>'
      : '<i class="ki-duotone ki-toggle-on fs-2"><span class="path1"></span><span class="path2"></span></i>',
  );
  $toggle.on("click", function () {
    toggleActive(coupon.id, !coupon.isActive);
  });

  var $delete = $(
    '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-danger" title="حذف">',
  ).append(
    '<i class="ki-duotone ki-trash fs-2"><span class="path1"></span><span class="path2"></span><span class="path3"></span><span class="path4"></span><span class="path5"></span></i>',
  );
  $delete.on("click", function () {
    openDeleteModal(coupon.id);
  });

  $row.append($('<td class="text-end nowrap-cell">').append($edit, $toggle, $delete));

  return $row[0];
}
//#endregion

//#region Loading
/** Fetches every row and rebuilds the cache the modals read. */
function loadRows() {
  return $.getJSON(location.pathname + "?handler=Rows").then(function (res) {
    var data = (res && res.data) || [];
    var nodes = [];

    rowsById = {};
    for (var i = 0; i < data.length; i++) {
      rowsById[data[i].id] = data[i];
      nodes.push(buildCouponRow(data[i]));
    }

    return nodes;
  });
}

/** Reloads from the server and reinjects every row into the initialised DataTable. */
function refreshRows() {
  return loadRows()
    .done(function (rows) {
      $("#kt_coupons_table tbody").empty().append(rows);
      if (page) {
        page.table.clear();
        page.table.rows.add(rows).draw();
      }
    })
    .fail(function () {
      toastr.error("دریافت فهرست کدهای تخفیف ممکن نشد.", "خطا");
    });
}
//#endregion

//#region Form Helpers
/** Percentage ↔ Toman unit + hint swap on the Value field. */
function updateValueUnit() {
  var isPercentage = $("#Form_Type").val() === "Percentage";
  $("#Form_ValueUnit").text(isPercentage ? "%" : "تومان");
  $("#Form_ValueHint").text(
    isPercentage ? "درصد تخفیف (۱ تا ۹۹)." : "مبلغ ثابت تخفیف به تومان.",
  );
}

/** Fills the form from a coupon row (null = create mode). */
function fillCouponForm(coupon) {
  coupon = coupon || {};

  $("#Form_Code").val(coupon.code || "");
  $("#Form_Type").val((COUPON_TYPE[coupon.type] || {}).name || "Percentage");
  $("#Form_Value").val(coupon.value === undefined ? "" : coupon.value);
  $("#Form_MinOrderAmount").val(coupon.minOrderAmount === null || coupon.minOrderAmount === undefined ? "" : coupon.minOrderAmount);
  $("#Form_UsageLimit").val(coupon.usageLimit === null || coupon.usageLimit === undefined ? "" : coupon.usageLimit);

  // UsedCount is read-only and meaningless before the coupon exists.
  $("#Form_UsedCount").val(coupon.id ? coupon.usedCount : "");
  $("#CouponUsedCountGroup").toggleClass("d-none", !coupon.id);

  $("#Form_StartDate").val(dateInputValue(coupon.startDate));
  $("#Form_EndDate").val(dateInputValue(coupon.endDate));
  $("#Form_IsActive").prop("checked", coupon.isActive !== false);

  updateValueUnit();
}
//#endregion

//#region Validation (the rules the aggregate enforces, checked before the round-trip)
function validateCouponForm() {
  var errors = [];
  var $code = $("#Form_Code");
  var $value = $("#Form_Value");
  var $start = $("#Form_StartDate");
  var $end = $("#Form_EndDate");

  // Code: required, no spaces.
  var code = $code.val().trim();
  if (!code) {
    errors.push("کد تخفیف الزامی است.");
    $code.addClass("is-invalid");
  } else if (/\s/.test(code)) {
    errors.push("کد تخفیف نباید شامل فاصله باشد.");
    $code.addClass("is-invalid");
  } else {
    $code.removeClass("is-invalid");
  }

  // Value: > 0; at most 100 for a percentage.
  var value = parseFloat($value.val());
  var isPercentage = $("#Form_Type").val() === "Percentage";
  if (!value || value <= 0) {
    errors.push("مقدار تخفیف باید بزرگ‌تر از صفر باشد.");
    $value.addClass("is-invalid");
  } else if (isPercentage && value > 100) {
    errors.push("درصد تخفیف نباید بیشتر از ۱۰۰ باشد.");
    $value.addClass("is-invalid");
  } else {
    $value.removeClass("is-invalid");
  }

  // Dates: both required, the end not before the start.
  var start = $start.val().trim();
  var end = $end.val().trim();
  if (!start) {
    errors.push("تاریخ شروع الزامی است.");
    $start.addClass("is-invalid");
  } else {
    $start.removeClass("is-invalid");
  }
  if (!end) {
    errors.push("تاریخ پایان الزامی است.");
    $end.addClass("is-invalid");
  } else if (start && end < start) {
    errors.push("تاریخ پایان نباید قبل از تاریخ شروع باشد.");
    $end.addClass("is-invalid");
  } else {
    $end.removeClass("is-invalid");
  }

  // UsageLimit (optional) must be a positive integer.
  var limit = $("#Form_UsageLimit").val().trim();
  if (limit !== "" && parseInt(limit, 10) <= 0) {
    errors.push("محدودیت استفاده باید عددی بزرگ‌تر از صفر باشد.");
    $("#Form_UsageLimit").addClass("is-invalid");
  } else {
    $("#Form_UsageLimit").removeClass("is-invalid");
  }

  return errors;
}
//#endregion

//#region CRUD Page Configuration
function initPage() {
  page = AdminCrud.createPage({
    table: {
      selector: "#kt_coupons_table",
      options: {
        columnDefs: [{ orderable: false, targets: [-1] }],
      },
    },
    search: "#couponSearch",
    filters: [{ el: "#couponStatusFilter", test: AdminCrud.Filters.dataEquals("status") }],
    modal: {
      id: "kt_modal_coupon",
      titleEl: "#modal-coupon-title",
      submitBtn: "kt_coupon_submit",
    },
    deleteModal: {
      id: "kt_modal_delete_coupon",
      nameEl: "#delete-coupon-name",
    },
    texts: {
      createTitle: "افزودن کد تخفیف",
      editTitle: "ویرایش کد تخفیف",
      created: "کد تخفیف با موفقیت ایجاد شد.",
      updated: "تغییرات با موفقیت ذخیره شد.",
      deleted: "کد تخفیف با موفقیت حذف شد.",
    },

    // The row already carries every field the edit form shows, so opening it costs no request.
    loadItem: function (id) {
      return rowsById[id] || null;
    },

    fillForm: fillCouponForm,

    // The form fields, named exactly like the create/update command.
    getData: function () {
      return {
        code: $("#Form_Code").val().trim().toUpperCase(),
        type: $("#Form_Type").val(),
        value: $("#Form_Value").val().trim().replace(/[^\d.]/g, ""),
        minOrderAmount: $("#Form_MinOrderAmount").val().replace(/[^\d]/g, ""),
        usageLimit: $("#Form_UsageLimit").val().replace(/[^\d]/g, ""),
        startDate: $("#Form_StartDate").val().trim(),
        endDate: $("#Form_EndDate").val().trim(),
        isActive: $("#Form_IsActive").prop("checked"),
      };
    },

    validate: validateCouponForm,
    onSubmit: saveCoupon,
    onDelete: deleteCoupon,
  });
}
//#endregion

//#region Inline onclick Handlers (HTML compatibility)
function openCreateModal() {
  if (page) page.openCreate();
}

function submitCouponForm() {
  if (page) page.submit();
}

/** Edit from the row cache; the shared controller fills the form through loadItem. */
function openEditModal(id) {
  if (page) page.openEdit(id);
}

/** Enables or disables a coupon through ?handler=Toggle. */
function toggleActive(id, isActive) {
  postHandler("Toggle", { id: id, isActive: isActive })
    .done(function () {
      toastr.success(isActive ? "کد تخفیف فعال شد." : "کد تخفیف غیرفعال شد.", "موفق");
      refreshRows();
    })
    .fail(function (xhr) {
      var msg = (xhr && xhr.responseJSON && xhr.responseJSON.message) || "خطا در تغییر وضعیت کد تخفیف.";
      toastr.error(msg, "خطا");
    });
}

/** Opens the delete confirmation; the coupon is only ever soft-deleted (9.3). */
function openDeleteModal(id) {
  var coupon = rowsById[id];
  if (!coupon || !page) return;

  page.openDelete(id, coupon.code);
}

function confirmDelete() {
  if (page) page.confirmDelete();
}
//#endregion

//#region Boot
// Rows must be in the DOM before the DataTable initialises: at init the table registers its existing
// tbody rows, so they are appended once and never re-added with rows.add().
$(function () {
  loadRows()
    .done(function (rows) {
      $("#kt_coupons_table tbody").append(rows);
      initPage();
    })
    .fail(function () {
      initPage(); // still initialise so the page stays usable
      toastr.error("دریافت فهرست کدهای تخفیف ممکن نشد.", "خطا");
    });

  $(document).on("change", "#Form_Type", updateValueUnit);
});
//#endregion
//#endregion
