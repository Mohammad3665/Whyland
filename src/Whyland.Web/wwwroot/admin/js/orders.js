//#region Orders Page Scripts
/**
 * Admin «سفارشات» page (sections 7.1 / 7.2 of the UI/UX doc): a read-only DataTable of orders driven
 * by the same generic filter picker every other list page uses, plus the order-details modal.
 *
 *   GET ?handler=Rows    one page of rows (paging, sorting, search and filters server-side)
 *   GET ?handler=Fields  the generic filterable fields and their operators
 *   GET ?handler=Details one order with its customer, lines and latest payment
 *
 * The table, the picker and the server round-trip come from common/admin-table.js and
 * common/admin-crud.js. Orders are created by the storefront, so the page ships no mutation.
 */

var page; // shared CRUD controller
var picker; // the generic filter picker

//#region Enumerations
/** OrderStatus as the server stores it (0..3) → label and badge modifier. */
var ORDER_STATUS = {
  0: { label: "در انتظار پرداخت", badge: "warning" },
  1: { label: "پرداخت شده", badge: "success" },
  2: { label: "لغو شده", badge: "dark" },
  3: { label: "ناموفق", badge: "danger" },
};

/** PaymentStatus as the server stores it (0..3) → label and badge modifier. */
var PAYMENT_STATUS = {
  0: { label: "در انتظار", badge: "warning" },
  1: { label: "موفق", badge: "success" },
  2: { label: "ناموفق", badge: "danger" },
  3: { label: "لغو شده", badge: "dark" },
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

/** The order number the panel shows: a short, readable handle for the identifier. */
function orderNumber(id) {
  return "ORD-" + String(id).split("-")[0].toUpperCase();
}
//#endregion

//#region Server Connectivity
/** The generic picker's committed and typed conditions, sent with every table request. */
function orderConditions() {
  return picker ? picker.conditions() : [];
}

/** Reads one handler of this page as JSON. */
function getJson(handler, data) {
  return $.getJSON(AdminTable.handlerUrl(handler), data || {});
}

function reloadTable() {
  if (page) page.table.ajax.reload(null, false);
}
//#endregion

//#region Row Rendering
/** Fills one row of the nine-column server-side table. */
function fillOrderRow(row, order) {
  var $cells = $("td", row);

  $cells
    .eq(0)
    .append($("<span class='text-gray-800 fw-bold' dir='ltr'>").text(orderNumber(order.id)));
  $cells
    .eq(1)
    .append($("<span class='text-gray-800 fw-bold nowrap-cell'>").text(order.customerName || "—"));
  $cells
    .eq(2)
    .append($("<span class='text-gray-800 fw-bold nowrap-cell'>").text(money(order.totalAmount)));

  if (order.couponCode) {
    $cells
      .eq(3)
      .append($("<span class='badge badge-light-success' dir='ltr'>").text(order.couponCode));
  } else {
    $cells.eq(3).append($("<span class='text-muted'>").text("—"));
  }

  $cells
    .eq(4)
    .append($("<span class='text-gray-800 nowrap-cell'>").text(money(order.couponDiscountAmount)));

  $cells.eq(5).append(enumBadge(ORDER_STATUS, order.status));
  $cells
    .eq(6)
    .append($("<span class='text-gray-600 fs-7'>").text(faDate(order.createdAt)));

  if (order.paidAt) {
    $cells.eq(7).append($("<span class='text-gray-600 fs-7'>").text(faDate(order.paidAt)));
  } else {
    $cells.eq(7).append($("<span class='text-muted fs-7'>").text("—"));
  }

  var $details = $(
    '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-info" title="مشاهده جزئیات">',
  ).append(
    '<i class="ki-duotone ki-eye fs-2"><span class="path1"></span><span class="path2"></span><span class="path3"></span></i>',
  );
  // Bound with a closure so user data never lands inside an inline onclick string.
  $details.on("click", function () {
    openDetailsModal(order.id);
  });
  $cells.eq(8).addClass("text-end nowrap-cell").append($details);
}
//#endregion

//#region Details Modal (7.2)
/** Fills the read-only details modal from ?handler=Details and shows it. */
function openDetailsModal(id) {
  getJson("Details", { id: id })
    .done(function (res) {
      if (!res || !res.isSuccess) {
        toastr.error((res && res.message) || "دریافت جزئیات سفارش ممکن نشد.", "خطا");
        return;
      }

      var order = res.data;

      $("#details-order-number").text(orderNumber(order.id));
      $("#details-user-name").text(order.customerName || "—");
      $("#details-status").html(enumBadge(ORDER_STATUS, order.status));
      $("#details-created-at").text(faDate(order.createdAt) || "—");

      if (order.paidAt) {
        $("#details-paid-at").text(faDate(order.paidAt));
      } else {
        $("#details-paid-at").html('<span class="text-muted">—</span>');
      }

      // The expiry only means something while the order is still waiting for its money.
      if (order.status === 0 && order.expiresAt) {
        $("#details-expires-wrapper").removeClass("d-none");
        $("#details-expires-at").text(faDate(order.expiresAt));
      } else {
        $("#details-expires-wrapper").addClass("d-none");
      }

      var $body = $("#details-items-body").empty();
      var items = order.items || [];

      if (!items.length) {
        $body.html('<tr><td colspan="4" class="text-center text-muted py-4">آیتمی ثبت نشده است</td></tr>');
      } else {
        items.forEach(function (item) {
          $body.append(
            $("<tr>")
              .append($('<td class="text-start ps-0 text-gray-800 fw-semibold">').text(item.name))
              .append($('<td class="text-center">').text(item.quantity))
              .append($('<td class="text-end text-gray-700">').text(toman(item.unitPrice)))
              .append($('<td class="text-end pe-0 text-gray-800 fw-bold">').text(toman(item.totalPrice))),
          );
        });
      }

      if (order.couponCode) {
        $("#details-coupon-code").html(
          '<span class="badge badge-light-success" dir="ltr">' + order.couponCode + "</span>",
        );
        $("#details-coupon-amount").text(toman(order.couponDiscountAmount));
      } else {
        $("#details-coupon-code").html('<span class="text-muted">بدون کد تخفیف</span>');
        $("#details-coupon-amount").html('<span class="text-muted">—</span>');
      }

      if (order.paymentMethod !== null && order.paymentMethod !== undefined) {
        $("#details-payment-method").text(PAYMENT_METHOD[order.paymentMethod] || "—");
        $("#details-payment-status").html(enumBadge(PAYMENT_STATUS, order.paymentStatus));
        $("#details-payment-amount").text(toman(order.paymentAmount));
        $("#details-tracking-number").text(order.trackingNumber || "—");
      } else {
        $("#details-payment-method").html('<span class="text-muted">—</span>');
        $("#details-payment-status").html('<span class="text-muted">—</span>');
        $("#details-payment-amount").html('<span class="text-muted">—</span>');
        $("#details-tracking-number").html('<span class="text-muted">—</span>');
      }

      $("#details-total-amount").text(toman(order.totalAmount));

      AdminCrud.Utils.showModal("kt_modal_order_details");
    })
    .fail(function () {
      toastr.error("دریافت جزئیات سفارش ممکن نشد.", "خطا");
    });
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
      selector: "#kt_orders_table",
      options: {
        serverSide: true,
        processing: true,
        searching: false, // the generic picker is the search and filter UI
        order: [],
        pageLength: 10,
        lengthMenu: [10, 25, 50, 100],
        ajax: AdminTable.serverSideAjax({
          conditions: orderConditions,
          errorMessage: "خطا در دریافت لیست سفارش‌ها.",
        }),
        columns: [
          { data: null, defaultContent: "", name: "id" },
          { data: null, defaultContent: "", name: "customerName" },
          { data: null, defaultContent: "", name: "totalAmount" },
          { data: null, defaultContent: "", name: "couponCode" },
          { data: null, defaultContent: "", name: "couponDiscountAmount" },
          { data: null, defaultContent: "", name: "status" },
          { data: null, defaultContent: "", name: "createdAt" },
          { data: null, defaultContent: "", name: "paidAt" },
          { data: null, defaultContent: "", name: "", orderable: false },
        ],
        columnDefs: [{ orderable: false, targets: [8] }],
        createdRow: fillOrderRow,
      },
    },
    // The page has no create/edit/delete: the details modal doubles as the controller's stubs.
    modal: {
      id: "kt_modal_order_details",
      titleEl: "#details-order-number",
      submitBtn: "details-order-number",
    },
    deleteModal: {
      id: "kt_modal_order_details",
      nameEl: "#details-order-number",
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

  picker.load()
    .always(function () {
      initPage();
      AdminTable.openFromUrl(page && page.table, openDetailsModal);
    })
    .fail(function () {
      toastr.error("خطا در دریافت اطلاعات پایهٔ صفحه.", "خطا");
    });
});
//#endregion
//#endregion
