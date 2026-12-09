var ticketPage;
var picker;
var quickStatus = "";
var pendingDeleteTicketId = null;

var TICKET_STATUS = {
  1: { label: "جدید (منتظر پاسخ)", badge: "warning" },
  2: { label: "پاسخ داده‌شده", badge: "success" },
  3: { label: "پاسخ کاربر", badge: "danger" },
  4: { label: "بسته شده", badge: "secondary" },
};

var TICKET_PRIORITY = {
  1: { label: "کم", badge: "info" },
  2: { label: "عادی", badge: "primary" },
  3: { label: "فوری", badge: "danger" },
};

function ticketConditions() {
  var list = picker ? picker.conditions().slice() : [];
  if (quickStatus) {
    list.push({ property: "Status", operator: "Equals", value: quickStatus });
  }
  return list;
}

function setQuickStatusUi(selected) {
  quickStatus = selected || "";
  $(".js-quick-status").each(function () {
    var $btn = $(this);
    var status = String($btn.attr("data-status") || "");
    var activeCls = $btn.attr("data-active-class") || "btn-primary";
    var inactiveCls = $btn.attr("data-inactive-class") || "btn-light-primary";
    var isSelected = status === quickStatus;

    $btn.toggleClass("active", isSelected);
    $btn.removeClass(isSelected ? inactiveCls : activeCls).addClass(isSelected ? activeCls : inactiveCls);
  });
}

function reloadTicketsTable() {
  if (ticketPage && ticketPage.table) {
    ticketPage.table.ajax.reload(null, false);
  }
}

function addFilterCondition() {
  if (picker) picker.add();
}

function clearFilterConditions() {
  setQuickStatusUi("");
  if (picker) picker.clear();
  else reloadTicketsTable();
}

function renderEnumBadge(map, val) {
  var entry = map[val];
  if (!entry) return '<span class="text-muted">—</span>';
  return '<span class="badge badge-light-' + entry.badge + '">' + entry.label + "</span>";
}

function fillTicketRow(row, item) {
  var $cells = $("td", row);
  var routeHolder = document.getElementById("supportTicketRoutes");
  var detailsPrefix = routeHolder ? routeHolder.getAttribute("data-details-url-prefix") : "";
  var detailsUrl = detailsPrefix + encodeURIComponent(item.id);

  $cells.eq(0).append(
    $('<a class="fw-bold text-gray-900 text-hover-primary" dir="ltr">')
      .attr("href", detailsUrl)
      .text("#" + item.number)
  );

  $cells.eq(1).append(
    $('<a class="fw-bold text-gray-900 text-hover-primary d-block text-truncate" style="max-width:260px;">')
      .attr("href", detailsUrl)
      .attr("title", item.subject)
      .text(item.subject)
  );

  var $customer = $('<div class="d-flex flex-column">').append(
    $('<span class="text-gray-800 fw-semibold">').text(item.customerName || "—")
  );
  if (item.customerPhone) {
    $customer.append($('<span class="text-muted fs-8" dir="ltr">').text(item.customerPhone));
  }
  $cells.eq(2).append($customer);

  // Two lines at most: a long department and topic pair must not push the row to three lines.
  var $dept = $('<div class="line-clamp-2" style="max-width:280px;">')
    .append($('<span class="text-gray-800 fw-semibold fs-7 d-block">').text(item.departmentName))
    .append($('<span class="text-muted fs-8 d-block">').text(item.topicTitle));
  $cells.eq(3).append($dept);

  $cells.eq(4).addClass("text-center").append(renderEnumBadge(TICKET_PRIORITY, item.priority));
  $cells.eq(5).addClass("text-center").append(renderEnumBadge(TICKET_STATUS, item.status));
  // The activity date stays on one line and takes the least room, so the user column gets the rest.
  $cells.eq(6).append($('<span class="text-gray-600 fs-7 text-nowrap">').text(AdminTable.faDate(item.lastMessageAt)));

  var $actions = $('<div class="d-inline-flex align-items-center">');
  var $viewBtn = $(
    '<a class="btn btn-sm btn-icon btn-bg-light btn-active-color-info" title="مشاهده و پاسخ">' +
      '<i class="ki-duotone ki-eye fs-2"><span class="path1"></span><span class="path2"></span><span class="path3"></span></i></a>'
  ).attr("href", detailsUrl);
  $actions.append($viewBtn);

  if ($("#canDeleteTickets").val() === "1") {
    $viewBtn.addClass("me-1");
    var $del = $(
      '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-danger" title="حذف">' +
        '<i class="ki-duotone ki-trash fs-2"><span class="path1"></span><span class="path2"></span><span class="path3"></span><span class="path4"></span><span class="path5"></span></i></button>'
    ).on("click", function () {
      pendingDeleteTicketId = item.id;
      $("#deleteTicketLabel").text("#" + item.number + " — " + item.subject);
      AdminCrud.Utils.showModal("kt_modal_ticket_delete");
    });
    $actions.append($del);
  }

  $cells.eq(7).addClass("text-end nowrap-cell").append($actions);
}

function initTicketsTable() {
  ticketPage = AdminCrud.createPage({
    table: {
      selector: "#kt_support_tickets_table",
      options: {
        serverSide: true,
        processing: true,
        searching: false,
        order: [],
        pageLength: 10,
        lengthMenu: [10, 25, 50, 100],
        ajax: AdminTable.serverSideAjax({
          conditions: ticketConditions,
          errorMessage: "خطا در دریافت لیست تیکت‌ها.",
        }),
        columns: [
          { data: null, defaultContent: "", name: "number" },
          { data: null, defaultContent: "", name: "subject" },
          { data: null, defaultContent: "", name: "customerName" },
          { data: null, defaultContent: "", name: "departmentName" },
          { data: null, defaultContent: "", name: "priority" },
          { data: null, defaultContent: "", name: "status" },
          { data: null, defaultContent: "", name: "lastMessageAt" },
          { data: null, defaultContent: "", name: "", orderable: false },
        ],
        columnDefs: [{ orderable: false, targets: [7] }],
        createdRow: fillTicketRow,
      },
    },
    modal: {
      id: "kt_modal_ticket_delete",
      titleEl: "#deleteTicketLabel",
      submitBtn: "confirmDeleteTicketBtn",
    },
    deleteModal: {
      id: "kt_modal_ticket_delete",
      nameEl: "#deleteTicketLabel",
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
    onChange: reloadTicketsTable,
  });

  picker.load().always(function () {
    initTicketsTable();
  });

  $(".js-quick-status").on("click", function () {
    setQuickStatusUi($(this).attr("data-status") || "");
    reloadTicketsTable();
  });

  $("#confirmDeleteTicketBtn").on("click", function () {
    if (!pendingDeleteTicketId) return;
    var btn = document.getElementById("confirmDeleteTicketBtn");
    btn.setAttribute("data-kt-indicator", "on");
    btn.disabled = true;

    $.ajax({
      url: AdminTable.handlerUrl("Delete"),
      type: "POST",
      headers: { RequestVerificationToken: $('input[name="__RequestVerificationToken"]').val() },
      data: { id: pendingDeleteTicketId },
    })
      .done(function (res) {
        if (res && res.isSuccess) {
          AdminCrud.Utils.hideModal("kt_modal_ticket_delete");
          toastr.success("تیکت به سطل آشغال منتقل شد.", "موفق");
          reloadTicketsTable();
        } else {
          toastr.error((res && res.message) || "حذف انجام نشد.", "خطا");
        }
      })
      .fail(function (xhr) {
        toastr.error((xhr.responseJSON && xhr.responseJSON.message) || "خطا در حذف تیکت.", "خطا");
      })
      .always(function () {
        btn.removeAttribute("data-kt-indicator");
        btn.disabled = false;
      });
  });

  document.addEventListener("whyland:support-inbox-updated", function () {
    reloadTicketsTable();
  });
});
