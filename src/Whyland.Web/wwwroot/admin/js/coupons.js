//#region Coupons Page Scripts
/**
 * Admin «کدهای تخفیف» page (sections 9.1–9.3 of the UI/UX doc): the coupon table with create/edit
 * modal, enable/disable toggle and soft-delete confirmation.
 *
 *   GET  ?handler=Rows   one page of rows (paging, sorting and the generic picker's conditions are
 *                        resolved by the server, together with the derived status)
 *   GET  ?handler=Fields the generic filterable fields and their operators
 *   POST ?handler=Create form-encoded create
 *   POST ?handler=Update form-encoded update (id)
 *   POST ?handler=Toggle form-encoded { id, isActive }
 *   POST ?handler=Delete form-encoded delete (id, soft delete)
 *
 * The table, the filter picker and the server round-trip come from common/admin-table.js and
 * common/admin-crud.js; this file keeps only what belongs to a coupon: its columns, the two
 * coupon-specific picker kinds, its modals and the toggle.
 */

var page;          // shared CRUD page controller
var rowsById = {}; // the rows of the last page load, so edit/delete open without a lookup
var picker;        // the generic filter picker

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

/** The same five states as plain labels, for the filter picker's chips. */
var STATUS_LABELS = {
  Active: "فعال",
  Scheduled: "زمان‌بندی‌شده",
  Expired: "منقضی",
  Exhausted: "اتمام سهمیه",
  Inactive: "غیرفعال",
};

/** CouponType as the server stores it → the label and the name the form select uses. */
var COUPON_TYPE = {
  0: { label: "درصدی", name: "Percentage" },
  1: { label: "مبلغ ثابت", name: "FixedAmount" },
};

/** The same two kinds by the name the filter options carry. */
var TYPE_LABELS = {
  Percentage: "درصدی",
  FixedAmount: "مبلغ ثابت",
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

/** The value of a date field (yyyy-MM-dd) for the given coupon date. */
function dateInputValue(value) {
  return value ? String(value).slice(0, 10) : "";
}

/** A money amount without the currency name, for a column whose header already says it. */
function money(amount) {
  if (amount === null || amount === undefined) return "—";
  return Number(amount).toLocaleString("en-US");
}
//#endregion

//#region Server Connectivity (Razor Page handlers)
/** The picker's committed and typed conditions, sent with every table request. */
function couponConditions() {
  return picker ? picker.conditions() : [];
}

/** Re-queries the current page after a filter change, a save or a toggle. */
function reloadTable() {
  if (page) page.table.ajax.reload(null, false);
}

/** Saves the create/edit modal through ?handler=Create / ?handler=Update. */
function saveCoupon(data, mode) {
  return AdminTable.postHandler(mode === "create" ? "Create" : "Update", data).done(reloadTable);
}

/** Soft-deletes a coupon by id through ?handler=Delete. */
function deleteCoupon(id) {
  return AdminTable.postHandler("Delete", { id: id }).done(reloadTable);
}
//#endregion

//#region Row Rendering
/** Fills one row of the nine-column server-side table and keeps it for the modals. */
function fillCouponRow(row, coupon) {
  var $cells = $("td", row);
  var type = COUPON_TYPE[coupon.type] || { label: "—" };

  rowsById[coupon.id] = coupon;

  $cells.eq(0).append($('<span class="text-gray-800 fw-bold" dir="ltr">').text(coupon.code));
  $cells.eq(1).append($('<span class="badge badge-light-info">').text(type.label));
  $cells
    .eq(2)
    .append(
      $('<span class="text-gray-800 fw-bold" dir="ltr">').text(
        coupon.type === 0 ? coupon.value + "%" : money(coupon.value),
      ),
    );
  $cells
    .eq(3)
    .append(
      coupon.minOrderAmount
        ? $('<span class="text-gray-700 nowrap-cell">').text(money(coupon.minOrderAmount))
        : $('<span class="text-muted">').text("—"),
    );
  $cells
    .eq(4)
    .append(
      $('<span class="text-gray-800 fw-bold nowrap-cell">').text(coupon.usedCount),
      $('<span class="text-muted fs-8">').text(coupon.usageLimit ? " / " + coupon.usageLimit : " / نامحدود"),
    );
  $cells.eq(5).append($('<span class="text-gray-600 fs-7 nowrap-cell">').text(faCouponDate(coupon.startDate)));
  $cells.eq(6).append($('<span class="text-gray-600 fs-7 nowrap-cell">').text(faCouponDate(coupon.endDate)));
  $cells
    .eq(7)
    .addClass("text-center")
    .html(STATUS_BADGE[coupon.status] || '<span class="text-muted">—</span>');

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

  $cells.eq(8).addClass("text-end nowrap-cell").append($edit, $toggle, $delete);
}
//#endregion

//#region Form Helpers
/** Percentage ↔ Toman unit + hint swap on the Value field. */
function updateValueUnit() {
  var isPercentage = $("#Form_Type").val() === "Percentage";
  $("#Form_ValueUnit").text(isPercentage ? "%" : "تومان");
  $("#Form_ValueHint").text(
    isPercentage ? "درصد تخفیف (بزرگ‌تر از ۰ و کوچک‌تر از ۱۰۰)." : "مبلغ ثابت تخفیف به تومان.",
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

  // Written through the picker, so its calendar shows the same day as the field.
  AdminTable.setDateValue("#Form_StartDate", dateInputValue(coupon.startDate));
  AdminTable.setDateValue("#Form_EndDate", dateInputValue(coupon.endDate));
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

  // Value: > 0; strictly < 100 for a percentage (s13.5.2).
  var value = parseFloat($value.val());
  var isPercentage = $("#Form_Type").val() === "Percentage";
  if (!value || value <= 0) {
    errors.push("مقدار تخفیف باید بزرگ‌تر از صفر باشد.");
    $value.addClass("is-invalid");
  } else if (isPercentage && value >= 100) {
    errors.push("درصد تخفیف باید کوچک‌تر از ۱۰۰ باشد.");
    $value.addClass("is-invalid");
  } else {
    $value.removeClass("is-invalid");
  }

  // Dates: both required, the end not before the start. The field shows a Jalali label, so the
  // comparison uses the Gregorian day the picker keeps behind it.
  var start = AdminTable.getDateValue("#Form_StartDate");
  var end = AdminTable.getDateValue("#Form_EndDate");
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

//#region Filter Kinds (coupon-specific value boxes of the generic picker)
/**
 * The two coupon fields whose stored value is not something an operator should read: the type and
 * the derived status. Their boxes list the names the server filters on, with the Persian wording
 * the table shows, and the chip repeats the same wording.
 */
var couponFilterKinds = {
  couponType: {
    fill: function ($select) {
      $select.append($("<option>").val("").text("انتخاب نوع..."));
      Object.keys(TYPE_LABELS).forEach(function (name) {
        $select.append($("<option>").val(name).text(TYPE_LABELS[name]));
      });
    },
    label: function (field, value) {
      return value
        .split(",")
        .map(function (part) {
          return TYPE_LABELS[part] || part;
        })
        .join("، ");
    },
  },
  couponStatus: {
    fill: function ($select) {
      $select.append($("<option>").val("").text("انتخاب وضعیت..."));
      Object.keys(STATUS_LABELS).forEach(function (name) {
        $select.append($("<option>").val(name).text(STATUS_LABELS[name]));
      });
    },
    label: function (field, value) {
      return value
        .split(",")
        .map(function (part) {
          return STATUS_LABELS[part] || part;
        })
        .join("، ");
    },
  },
};
//#endregion

//#region CRUD Page Configuration
function initPage() {
  page = AdminCrud.createPage({
    table: {
      selector: "#kt_coupons_table",
      options: {
        serverSide: true,
        processing: true,
        searching: false, // the generic picker is the search and filter UI
        order: [],
        pageLength: 10,
        lengthMenu: [10, 25, 50, 100],
        ajax: AdminTable.serverSideAjax({
          conditions: couponConditions,
          errorMessage: "خطا در دریافت لیست کدهای تخفیف.",
        }),
        columns: [
          { data: null, defaultContent: "", name: "code" },
          { data: null, defaultContent: "", name: "type" },
          { data: null, defaultContent: "", name: "value" },
          { data: null, defaultContent: "", name: "minOrderAmount" },
          { data: null, defaultContent: "", name: "usedCount" },
          { data: null, defaultContent: "", name: "startDate" },
          { data: null, defaultContent: "", name: "endDate" },
          { data: null, defaultContent: "", name: "status" },
          { data: null, defaultContent: "", name: "", orderable: false },
        ],
        columnDefs: [{ orderable: false, targets: [8] }],
        createdRow: fillCouponRow,
      },
    },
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
        startDate: AdminTable.getDateValue("#Form_StartDate"),
        endDate: AdminTable.getDateValue("#Form_EndDate"),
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
  AdminTable.postHandler("Toggle", { id: id, isActive: isActive })
    .done(function () {
      toastr.success(isActive ? "کد تخفیف فعال شد." : "کد تخفیف غیرفعال شد.", "موفق");
      reloadTable();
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

function addFilterCondition() {
  if (picker) picker.add();
}

function clearFilterConditions() {
  if (picker) picker.clear();
}
//#endregion

//#region Boot
// The table is created once the picker knows its fields, so its first request can already carry
// the selected conditions. Paging, sorting and filtering all happen on the server.
$(function () {
  picker = AdminTable.filterPicker({
    fieldEl: "#filterField",
    operatorEl: "#filterOperator",
    valueWrapEl: "#filterValueWrap",
    chipsEl: "#filterChips",
    kinds: couponFilterKinds,
    onChange: reloadTable,
    datePicker: true, // the theme's calendar for the date fields
  });

  picker.load()
    .always(function () {
      initPage();
      AdminTable.openFromUrl(page && page.table, openEditModal);
    })
    .fail(function () {
      toastr.error("خطا در دریافت اطلاعات پایهٔ صفحه.", "خطا");
    });

  // The modal's two dates use the same calendar as the filter.
  AdminTable.initDatePicker($("#Form_StartDate"));
  AdminTable.initDatePicker($("#Form_EndDate"));

  $(document).on("change", "#Form_Type", updateValueUnit);
});
//#endregion
//#endregion
