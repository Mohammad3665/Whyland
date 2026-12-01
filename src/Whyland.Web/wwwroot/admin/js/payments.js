//#region Payments Page Scripts
/**
 * Admin «پرداخت‌ها» page (sections 8.1 / 8.2 of the UI/UX doc): a read-only DataTable of payment
 * attempts driven by the same generic filter picker every other list page uses, plus the
 * payment-details modal. Rows already carry their order, so the modal needs no second request.
 *
 *   GET ?handler=Rows    one page of rows (paging, sorting, search and filters server-side)
 *   GET ?handler=Fields  the generic filterable fields and their operators
 *
 * Attempts are opened by the payment flow, so the page ships no mutation.
 */

var page; // shared CRUD controller
var picker; // the generic filter picker

//#region Enumerations
/** PaymentStatus as the server stores it (0..3) → label and badge modifier. */
var PAYMENT_STATUS = {
  0: { label: "در انتظار", badge: "warning" },
  1: { label: "موفق", badge: "success" },
  2: { label: "ناموفق", badge: "danger" },
  3: { label: "لغو شده", badge: "dark" },
};

/** OrderStatus as the server stores it (0..3) → label and badge modifier. */
var ORDER_STATUS = {
  0: { label: "در انتظار پرداخت", badge: "warning" },
  1: { label: "پرداخت شده", badge: "success" },
  2: { label: "لغو شده", badge: "dark" },
  3: { label: "ناموفق", badge: "danger" },
};

/** PaymentMethod as the server stores it (0..2) → label. */
var PAYMENT_METHOD = {
  0: "درگاه بانکی",
  1: "زرین‌پال",
  2: "اسنپ‌پای",
};
//#endregion

//#region Formatting Helpers
/** A UTC timestamp as a Persian calendar date; empty when the value is missing. */
function faDate(value) {
  return AdminTable.faDate(value);
}

/** A money amount with thousands separators and the currency name. */
function toman(amount) {
  if (amount === null || amount === undefined) return "—";
  return Number(amount).toLocaleString("en-US") + " تومان";
}

/** A money amount without the currency name, for a column whose header already says it. */
function money(amount) {
  if (amount === null || amount === undefined) return "—";
  return Number(amount).toLocaleString("en-US");
}

/** A soft badge for one of the enumerations above; a dash when the value is missing. */
function enumBadge(table, value) {
  var entry = table[value];
  if (!entry) return '<span class="text-muted">—</span>';
  return '<span class="badge badge-light-' + entry.badge + '">' + entry.label + "</span>";
}

/** The order number the panel shows, matching the orders page. */
function orderNumber(id) {
  return "ORD-" + String(id).split("-")[0].toUpperCase();
}
//#endregion

//#region Server Connectivity
/** The generic picker's committed and typed conditions, sent with every table request. */
function paymentConditions() {
  return picker ? picker.conditions() : [];
}

function reloadTable() {
  if (page) page.table.ajax.reload(null, false);
}
//#endregion

//#region Row Rendering
/** Fills one row of the eight-column server-side table. */
function fillPaymentRow(row, payment) {
  var $cells = $("td", row);

  $cells
    .eq(0)
    .append($("<span class='text-gray-800 fw-bold' dir='ltr'>").text(orderNumber(payment.orderId)));
  $cells
    .eq(1)
    .append($("<span class='text-gray-800 fw-bold'>").text(payment.customerName || "—"));
  $cells
    .eq(2)
    .append($("<span class='badge badge-light-info'>").text(PAYMENT_METHOD[payment.paymentMethod] || "—"));
  $cells
    .eq(3)
    .append($("<span class='text-gray-800 fw-bold'>").text(money(payment.amount)));
  $cells.eq(4).append(enumBadge(PAYMENT_STATUS, payment.status));
  $cells.eq(5).append($("<span class='text-gray-600 fs-7'>").text(faDate(payment.createdAt)));

  if (payment.paidAt) {
    $cells.eq(6).append($("<span class='text-gray-600 fs-7'>").text(faDate(payment.paidAt)));
  } else {
    $cells.eq(6).append($("<span class='text-muted fs-7'>").text("—"));
  }

  var $details = $(
    '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-info" title="مشاهده جزئیات">',
  ).append(
    '<i class="ki-duotone ki-eye fs-2"><span class="path1"></span><span class="path2"></span><span class="path3"></span></i>',
  );
  $details.on("click", function () {
    openDetailsModal(payment);
  });
  $cells.eq(7).addClass("text-end nowrap-cell").append($details);
}
//#endregion

//#region Details Modal (8.2)
/** Fills the read-only details modal from the row and shows it. */
function openDetailsModal(payment) {
  if (!payment) return;

  $("#payment-details-order-no").text(orderNumber(payment.orderId));
  $("#payment-details-user").text(payment.customerName || "—");
  $("#payment-details-method").text(PAYMENT_METHOD[payment.paymentMethod] || "—");
  $("#payment-details-amount").text(toman(payment.amount));
  $("#payment-details-status").html(enumBadge(PAYMENT_STATUS, payment.status));
  $("#payment-details-tracking").text(payment.trackingNumber || "");

  if (payment.trackingNumber) {
    $("#payment-details-tracking-no").text(payment.trackingNumber);
  } else {
    $("#payment-details-tracking-no").html('<span class="text-muted">—</span>');
  }

  $("#payment-details-created").text(faDate(payment.createdAt) || "—");

  if (payment.paidAt) {
    $("#payment-details-paid").text(faDate(payment.paidAt));
  } else {
    $("#payment-details-paid").html('<span class="text-muted">—</span>');
  }

  $("#payment-details-order-status").html(enumBadge(ORDER_STATUS, payment.orderStatus));
  $("#payment-details-order-amount").text(toman(payment.orderTotalAmount));
  $("#payment-details-order-created").text(faDate(payment.orderCreatedAt) || "—");

  AdminCrud.Utils.showModal("kt_modal_payment_details");
}
//#endregion

//#region Inline onclick Handlers
function addFilterCondition() {
  if (picker) picker.add();
}

function clearFilterConditions() {
  if (picker) picker.clear();
}
//#endregion

//#region Boot
/** Builds the server-side table once the picker knows its fields. */
function initPage() {
  page = AdminCrud.createPage({
    table: {
      selector: "#kt_payments_table",
      options: {
        serverSide: true,
        processing: true,
        searching: false, // the generic picker is the search and filter UI
        order: [],
        pageLength: 10,
        lengthMenu: [10, 25, 50, 100],
        ajax: AdminTable.serverSideAjax({
          conditions: paymentConditions,
          errorMessage: "خطا در دریافت لیست پرداخت‌ها.",
        }),
        columns: [
          // The order number and the customer share the room the tracking column used to take;
          // the tracking number still shows in the details modal.
          { data: null, defaultContent: "", name: "orderId", width: "22%" },
          { data: null, defaultContent: "", name: "customerName", width: "22%" },
          { data: null, defaultContent: "", name: "paymentMethod" },
          { data: null, defaultContent: "", name: "amount" },
          { data: null, defaultContent: "", name: "status" },
          { data: null, defaultContent: "", name: "createdAt" },
          { data: null, defaultContent: "", name: "paidAt" },
          { data: null, defaultContent: "", name: "", orderable: false },
        ],
        columnDefs: [{ orderable: false, targets: [7] }],
        createdRow: fillPaymentRow,
      },
    },
    // The page has no create/edit/delete: the details modal doubles as the controller's stubs.
    modal: {
      id: "kt_modal_payment_details",
      titleEl: "#payment-details-tracking",
      submitBtn: "payment_details_back_btn",
    },
    deleteModal: {
      id: "kt_modal_payment_details",
      nameEl: "#payment-details-tracking",
    },
    texts: { createTitle: "", editTitle: "", created: "", updated: "", deleted: "" },
    fillForm: function () {},
    getData: function () {
      return {};
    },
  });
}

$(function () {
  picker = AdminTable.filterPicker({
    fieldEl: "#filterField",
    operatorEl: "#filterOperator",
    valueWrapEl: "#filterValueWrap",
    chipsEl: "#filterChips",
    onChange: reloadTable,
  });

  picker.load().always(initPage).fail(function () {
    toastr.error("خطا در دریافت اطلاعات پایهٔ صفحه.", "خطا");
  });
});
//#endregion
//#endregion
