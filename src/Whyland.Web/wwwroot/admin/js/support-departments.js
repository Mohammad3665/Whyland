(function (window, $) {
  "use strict";

  var rowsById = {};
  var detailsDeptId = null;
  var picker = null;

  function token() {
    return $('input[name="__RequestVerificationToken"]').val();
  }

  /** Persists the visual order produced by drag & drop through ?handler=Reorder. */
  function saveOrder(rows) {
    $.ajax({
      url: location.pathname + "?handler=Reorder",
      type: "POST",
      contentType: "application/json; charset=UTF-8",
      data: JSON.stringify(rows),
      headers: { RequestVerificationToken: token() },
    })
      .done(function (res) {
        if (res && res.isSuccess) {
          toastr.success("ترتیب دپارتمان‌ها با موفقیت ذخیره شد.", "موفق");
        } else {
          toastr.error((res && res.message) || "خطا در ذخیره ترتیب.", "خطا");
          window.page.table.ajax.reload(null, false);
        }
      })
      .fail(function () {
        toastr.error("خطا در ذخیره ترتیب.", "خطا");
        window.page.table.ajax.reload(null, false);
      });
  }

  function redrawDepartmentsTable() {
    if (window.page && window.page.table) {
      window.page.table.draw();
    }
  }

  window.addFilterCondition = function () {
    if (picker) picker.add();
  };

  window.clearFilterConditions = function () {
    if (picker) picker.clear();
  };

  function openDeptDetailsModal(id) {
    var item = rowsById[id];
    if (!item) return;

    detailsDeptId = id;
    $("#details-dept-name").text(item.name);
    $("#details-dept-description").text(item.description || "بدون توضیحات راهنما");
    $("#details-dept-order").text(item.displayOrder);
    $("#details-dept-topics").text(item.topicCount);
    $("#details-dept-open-tickets").text(item.openTicketCount);
    $("#details-dept-status").html(
      item.isActive
        ? '<span class="badge badge-light-success">فعال</span>'
        : '<span class="badge badge-light-secondary">غیرفعال</span>'
    );
    $("#details-dept-created-at").text(AdminTable.faDateTime(item.createdAt) || "—");

    if (item.updatedAt) {
      $("#details-dept-updated-at").text(AdminTable.faDateTime(item.updatedAt));
      $("#details-dept-updated-wrapper").removeClass("d-none");
    } else {
      $("#details-dept-updated-wrapper").addClass("d-none");
    }

    AdminCrud.Utils.showModal("kt_modal_department_details");
  }

  window.openDeptEditFromDetails = function () {
    if (!detailsDeptId) return;
    var targetId = detailsDeptId;
    AdminCrud.Utils.hideModal("kt_modal_department_details");
    window.page.openEdit(targetId);
  };

  function fillRow(row, item) {
    rowsById[item.id] = item;
    $(row).attr("data-id", item.id).data("entity", item);
    var $cells = $("td", row);

    // Column 0 is the empty cell that holds the Responsive expand button.
    $cells.eq(0).addClass("dtr-control-col");

    $cells.eq(1)
      .addClass("reorder text-center")
      .append(
        '<div class="d-flex align-items-center justify-content-center">' +
          '<i class="ki-duotone ki-burger-menu-2 fs-2 text-gray-400 cursor-move me-2">' +
          '<span class="path1"></span><span class="path2"></span><span class="path3"></span>' +
          '<span class="path4"></span><span class="path5"></span><span class="path6"></span>' +
          '<span class="path7"></span><span class="path8"></span><span class="path9"></span><span class="path10"></span>' +
          "</i>" +
          '<span class="dept-order badge badge-light fw-bold"></span>' +
          "</div>"
      );
    $cells.eq(1).find(".dept-order").attr("data-value", item.displayOrder).text(item.displayOrder);
    $cells.eq(2).append($('<span class="text-gray-900 fw-bold">').text(item.name));
    $cells.eq(3).append(
      $('<span class="dept-desc-clamp text-gray-600 fs-7">')
        .attr("title", item.description || "")
        .text(item.description || "—")
    );
    $cells.eq(4).addClass("text-center").append($('<span class="badge badge-light-primary">').text(item.topicCount + " موضوع"));
    $cells.eq(5).addClass("text-center").append(
      $('<span class="badge">')
        .addClass(item.openTicketCount > 0 ? "badge-light-warning" : "badge-light")
        .text(item.openTicketCount)
    );
    $cells.eq(6).addClass("text-center").append(
      item.isActive
        ? '<span class="badge badge-light-success">فعال</span>'
        : '<span class="badge badge-light-secondary">غیرفعال</span>'
    );

    var routeHolder = document.getElementById("supportDepartmentRoutes");
    var topicsBaseUrl = routeHolder ? routeHolder.getAttribute("data-topics-url") : "";
    var topicsHref = topicsBaseUrl + "?departmentId=" + encodeURIComponent(item.id);

    var $topicsBtn = $(
      '<a class="btn btn-sm btn-icon btn-bg-light btn-active-color-success me-1" title="موضوعات دپارتمان">' +
        '<i class="ki-duotone ki-category fs-2"><span class="path1"></span><span class="path2"></span><span class="path3"></span><span class="path4"></span></i></a>'
    ).attr("href", topicsHref);

    var $detailsBtn = $(
      '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-info me-1" title="مشاهده جزئیات">' +
        '<i class="ki-duotone ki-eye fs-2"><span class="path1"></span><span class="path2"></span><span class="path3"></span></i></button>'
    ).on("click", function () {
      openDeptDetailsModal(item.id);
    });

    var $editBtn = $(
      '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-primary me-1" title="ویرایش">' +
        '<i class="ki-duotone ki-pencil fs-2"><span class="path1"></span><span class="path2"></span></i></button>'
    ).on("click", function () {
      window.page.openEdit(item.id);
    });

    var $delBtn = $(
      '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-danger" title="حذف">' +
        '<i class="ki-duotone ki-trash fs-2"><span class="path1"></span><span class="path2"></span><span class="path3"></span><span class="path4"></span><span class="path5"></span></i></button>'
    ).on("click", function () {
      window.page.openDelete(item.id, item.name);
    });

    $cells.eq(7).addClass("text-end nowrap-cell").append($topicsBtn, $detailsBtn, $editBtn, $delBtn);
  }

  function initDepartmentsPage() {
    AdminTable.clientFilter(
      "kt_support_departments_table",
      function () {
        return picker ? picker.conditions() : [];
      },
      function () {
        return picker ? picker.fields() : [];
      }
    );

    window.page = AdminCrud.createPage({
      table: {
        selector: "#kt_support_departments_table",
        options: $.extend(true, AdminCrud.rowReorderOptions(), {
          searching: false,
          ajax: {
            url: AdminTable.handlerUrl("Rows"),
            dataSrc: "data",
          },
          columns: [
            { data: null, defaultContent: "", orderable: false },
            { data: "displayOrder", defaultContent: "" },
            { data: "name", defaultContent: "" },
            { data: "description", defaultContent: "" },
            { data: "topicCount", defaultContent: "" },
            { data: "openTicketCount", defaultContent: "" },
            { data: "isActive", defaultContent: "" },
            { data: null, defaultContent: "", orderable: false },
          ],
          columnDefs: [
            { orderable: false, targets: [0, 1, 7] },
            { className: "all", targets: 1 },
            { className: "dtr-control", targets: 0 },
          ],
          createdRow: function (row, data) {
            $("td", row).empty();
            fillRow(row, data);
          },
        }),
      },
      modal: {
        id: "kt_modal_department",
        titleEl: "#deptModalTitle",
        submitBtn: "deptSubmitBtn",
      },
      deleteModal: {
        id: "kt_modal_department_delete",
        nameEl: "#deleteDeptName",
      },
      texts: {
        createTitle: "افزودن دپارتمان جدید",
        editTitle: "ویرایش دپارتمان",
        created: "دپارتمان با موفقیت ایجاد شد.",
        updated: "دپارتمان با موفقیت ویرایش شد.",
        deleted: "دپارتمان به سطل آشغال منتقل شد.",
      },
      loadItem: function (id) {
        return rowsById[id] || null;
      },
      fillForm: function (item) {
        $("#deptName").val(item ? item.name : "");
        $("#deptDescription").val(item ? item.description || "" : "");
        $("#deptDisplayOrder").val(
          item
            ? window.deptReorder.orderOf(item.id, item.displayOrder)
            : window.deptReorder.getNextOrder()
        );
        $("#deptIsActive").prop("checked", item ? !!item.isActive : true);
      },
      getData: function () {
        return {
          Name: $.trim($("#deptName").val()),
          Description: $.trim($("#deptDescription").val()),
          DisplayOrder: Number($("#deptDisplayOrder").val()) || 0,
          IsActive: $("#deptIsActive").is(":checked"),
        };
      },
      validate: function () {
        var errs = [];
        if (!$.trim($("#deptName").val())) errs.push("نام دپارتمان الزامی است.");
        return errs;
      },
      onSubmit: function (data, mode) {
        var payload = {
          Name: data.Name,
          Description: data.Description,
          DisplayOrder: data.DisplayOrder,
          IsActive: data.IsActive,
        };
        if (mode === "edit") payload.Id = data.id;
        return AdminTable.postHandler(mode === "create" ? "Create" : "Update", payload).done(function () {
          window.page.table.ajax.reload(null, false);
        });
      },
      onDelete: function (id) {
        var btn = document.getElementById("deptDeleteConfirmBtn");
        if (btn) {
          btn.setAttribute("data-kt-indicator", "on");
          btn.disabled = true;
        }
        return AdminTable.postHandler("Delete", { id: id })
          .done(function () {
            delete rowsById[id];
            window.page.table.ajax.reload(null, false);
          })
          .always(function () {
            if (btn) {
              btn.removeAttribute("data-kt-indicator");
              btn.disabled = false;
            }
          });
      },
    });

    //#region Drag & Drop Reordering
    // Renumbers the «ترتیب» badges and persists the new order after a drop.
    window.deptReorder = AdminCrud.bindRowReorder(window.page.table, {
      badge: ".dept-order",
      orderCol: 1,
      logLabel: "Reorder support departments",
      successMsg: "ترتیب دپارتمان‌ها با موفقیت ذخیره شد.",
      onSave: saveOrder,
    });
    // Rows arrive asynchronously, so renumber after every draw.
    window.page.table.on("draw.dt", function () {
      window.deptReorder.renumber();
    });
    //#endregion
  }

  $(function () {
    picker = AdminTable.filterPicker({
      fieldEl: "#filterField",
      operatorEl: "#filterOperator",
      valueWrapEl: "#filterValueWrap",
      chipsEl: "#filterChips",
      onChange: redrawDepartmentsTable,
    });

    picker.load().always(function () {
      initDepartmentsPage();
    });
  });
})(window, jQuery);
