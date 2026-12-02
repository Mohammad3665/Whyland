//#region Invoices Page Scripts
/**
 * Admin «فاکتورها» page (sections 8.3 / 8.4 of the UI/UX doc): a read-only DataTable of issued
 * invoices driven by the same generic filter picker every other list page uses, the invoice-details
 * modal and the PDF download.
 *
 *   GET ?handler=Rows    one page of rows (paging, sorting, search and filters server-side)
 *   GET ?handler=Fields  the generic filterable fields and their operators
 *   GET ?handler=Details one invoice with its frozen snapshots and lines
 *   GET ?handler=Pdf     the same PDF the customer downloads
 *
 * An issued invoice is an immutable snapshot, so the page ships no create/edit/delete.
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

/** The PDF endpoint of one invoice. */
function pdfUrl(id) {
  return AdminTable.handlerUrl("Pdf") + "&id=" + encodeURIComponent(id);
}
//#endregion

//#region Server Connectivity
/** The generic picker's committed and typed conditions, sent with every table request. */
function invoiceConditions() {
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
function fillInvoiceRow(row, invoice) {
  var $cells = $("td", row);

  $cells
    .eq(0)
    .append($("<span class='text-gray-800 fw-bold' dir='ltr'>").text(invoice.invoiceNumber));
  $cells
    .eq(1)
    .append($("<span class='text-gray-700 fs-7' dir='ltr'>").text(orderNumber(invoice.orderId)));
  $cells
    .eq(2)
    .append($("<span class='text-gray-800 fw-bold nowrap-cell'>").text(invoice.customerName || "—"));
  $cells.eq(3).append($("<span class='text-gray-800'>").text(money(invoice.subtotal)));
  $cells.eq(4).append($("<span class='text-danger'>").text(money(invoice.discount)));
  $cells.eq(5).append($("<span class='text-gray-900 fw-bold'>").text(money(invoice.finalAmount)));
  $cells.eq(6).append(enumBadge(PAYMENT_STATUS, invoice.paymentStatus));
  $cells.eq(7).append($("<span class='text-gray-600 fs-7'>").text(faDate(invoice.invoiceDate)));

  var $details = $(
    '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-info" title="مشاهده جزئیات">',
  ).append(
    '<i class="ki-duotone ki-eye fs-2"><span class="path1"></span><span class="path2"></span><span class="path3"></span></i>',
  );
  // Bound with a closure so user data never lands inside an inline onclick string.
  $details.on("click", function () {
    openDetailsModal(invoice.id);
  });

  var $pdf = $(
    '<a class="btn btn-sm btn-icon btn-bg-light btn-active-color-primary ms-1" title="دانلود PDF" target="_blank" rel="noopener">',
  )
    .attr("href", pdfUrl(invoice.id))
    .append(
      '<i class="ki-duotone ki-file-down fs-2"><span class="path1"></span><span class="path2"></span></i>',
    );

  $cells.eq(8).addClass("text-end nowrap-cell").append($details).append($pdf);
}
//#endregion

//#region Details Modal (8.4)
/** Fills the read-only details modal from ?handler=Details and shows it. */
function openDetailsModal(id) {
  getJson("Details", { id: id })
    .done(function (res) {
      if (!res || !res.isSuccess) {
        toastr.error((res && res.message) || "دریافت جزئیات فاکتور ممکن نشد.", "خطا");
        return;
      }

      var invoice = res.data;

      $("#invoice-details-number").text(invoice.invoiceNumber);
      $("#invoice-details-order-no").text(orderNumber(invoice.orderId));
      $("#invoice-details-status").html(enumBadge(PAYMENT_STATUS, invoice.paymentStatus));
      $("#invoice-details-date").text(faDate(invoice.invoiceDate) || "—");
      $("#invoice-details-method").text(
        invoice.paymentMethod === null || invoice.paymentMethod === undefined
          ? "—"
          : PAYMENT_METHOD[invoice.paymentMethod] || "—",
      );
      $("#invoice-details-tracking").text(invoice.trackingNumber || "—");

      $("#invoice-details-customer-name").text(invoice.customerName || "—");
      $("#invoice-details-customer-phone").text(invoice.customerPhone || "—");
      $("#invoice-details-customer-email").text(invoice.customerEmail || "—");

      var $body = $("#invoice-details-items-body").empty();
      var items = invoice.items || [];

      if (!items.length) {
        $body.html('<tr><td colspan="5" class="text-center text-muted py-4">آیتمی ثبت نشده است</td></tr>');
      } else {
        items.forEach(function (item) {
          $body.append(
            $("<tr>")
              .append($('<td class="text-start ps-0 text-gray-800 fw-semibold">').text(item.productName))
              .append($('<td class="text-center">').text(item.quantity))
              .append($('<td class="text-end text-gray-700">').text(toman(item.unitPrice)))
              .append($('<td class="text-end text-danger">').text(toman(item.discount)))
              .append($('<td class="text-end pe-0 text-gray-800 fw-bold">').text(toman(item.totalPrice))),
          );
        });
      }

      $("#invoice-details-subtotal").text(toman(invoice.subtotal));
      $("#invoice-details-discount").text(toman(invoice.discount));
      $("#invoice-details-tax").text(toman(invoice.tax));
      $("#invoice-details-total").text(toman(invoice.finalAmount));

      if (invoice.couponCode) {
        $("#invoice-details-coupon-code").html(
          '<span class="badge badge-light-success" dir="ltr">' + invoice.couponCode + "</span>",
        );
        $("#invoice-details-coupon-amount").text(toman(invoice.couponDiscount));
      } else {
        $("#invoice-details-coupon-code").html('<span class="text-muted">بدون کد تخفیف</span>');
        $("#invoice-details-coupon-amount").html('<span class="text-muted">—</span>');
      }

      $("#invoice-details-pdf").attr("href", pdfUrl(invoice.id));

      AdminCrud.Utils.showModal("kt_modal_invoice_details");
    })
    .fail(function () {
      toastr.error("دریافت جزئیات فاکتور ممکن نشد.", "خطا");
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
      selector: "#kt_invoices_table",
      options: {
        serverSide: true,
        processing: true,
        searching: false, // the generic picker is the search and filter UI
        order: [],
        pageLength: 10,
        lengthMenu: [10, 25, 50, 100],
        ajax: AdminTable.serverSideAjax({
          conditions: invoiceConditions,
          errorMessage: "خطا در دریافت لیست فاکتورها.",
        }),
        columns: [
          { data: null, defaultContent: "", name: "invoiceNumber" },
          { data: null, defaultContent: "", name: "orderId" },
          { data: null, defaultContent: "", name: "customerName" },
          { data: null, defaultContent: "", name: "subtotal" },
          { data: null, defaultContent: "", name: "discount" },
          { data: null, defaultContent: "", name: "finalAmount" },
          { data: null, defaultContent: "", name: "paymentStatus" },
          { data: null, defaultContent: "", name: "invoiceDate" },
          { data: null, defaultContent: "", name: "", orderable: false },
        ],
        columnDefs: [{ orderable: false, targets: [8] }],
        createdRow: fillInvoiceRow,
      },
    },
    // The page has no create/edit/delete: the details modal doubles as the controller's stubs.
    modal: {
      id: "kt_modal_invoice_details",
      titleEl: "#invoice-details-number",
      submitBtn: "invoice_details_back_btn",
    },
    deleteModal: {
      id: "kt_modal_invoice_details",
      nameEl: "#invoice-details-number",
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
