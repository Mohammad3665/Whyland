(function (window, $) {
  "use strict";

  var PRIORITY_BADGE = {
    1: { label: "کم", cls: "badge-light-info", enumName: "Low" },
    2: { label: "عادی", cls: "badge-light-primary", enumName: "Normal" },
    3: { label: "فوری", cls: "badge-light-danger", enumName: "High" },
  };

  var rowsById = {};
  var picker = null;

  function deptId() {
    return Number($("#currentDepartmentId").val()) || 0;
  }

  function token() {
    return $('input[name="__RequestVerificationToken"]').val();
  }

  function postForm(handler, payload) {
    var dfd = $.Deferred();
    $.ajax({
      url: "?handler=" + encodeURIComponent(handler) + "&departmentId=" + encodeURIComponent(deptId()),
      type: "POST",
      headers: { RequestVerificationToken: token() },
      data: payload,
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

  /** Persists the visual order produced by drag & drop through ?handler=Reorder. */
  function saveOrder(rows) {
    $.ajax({
      url: "?handler=Reorder&departmentId=" + encodeURIComponent(deptId()),
      type: "POST",
      contentType: "application/json; charset=UTF-8",
      data: JSON.stringify(rows),
      headers: { RequestVerificationToken: token() },
    })
      .done(function (res) {
        if (res && res.isSuccess) {
          toastr.success("ترتیب موضوعات با موفقیت ذخیره شد.", "موفق");
        } else {
          toastr.error((res && res.message) || "خطا در ذخیره ترتیب.", "خطا");
          window.topicPage.table.ajax.reload(null, false);
        }
      })
      .fail(function () {
        toastr.error("خطا در ذخیره ترتیب.", "خطا");
        window.topicPage.table.ajax.reload(null, false);
      });
  }

  function redrawTopicsTable() {
    if (window.topicPage && window.topicPage.table) {
      window.topicPage.table.draw();
    }
  }

  window.addFilterCondition = function () {
    if (picker) picker.add();
  };

  window.clearFilterConditions = function () {
    if (picker) picker.clear();
  };

  function fillRow(row, item) {
    rowsById[item.id] = item;
    var p = PRIORITY_BADGE[item.priority] || PRIORITY_BADGE[2];

    $(row).data(
      "entity",
      $.extend({}, item, {
        priority: p.enumName,
      })
    );

    $(row).attr("data-id", item.id);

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
          '<span class="topic-order badge badge-light fw-bold"></span>' +
          "</div>"
      );
    $cells.eq(1).find(".topic-order").attr("data-value", item.displayOrder).text(item.displayOrder);
    $cells.eq(2).append($('<span class="text-gray-900 fw-bold">').text(item.title));
    $cells.eq(3).addClass("text-center").append($('<span class="badge">').addClass(p.cls).text(p.label));
    $cells.eq(4).addClass("text-center").append(
      $('<span class="badge">')
        .addClass(item.openTicketCount > 0 ? "badge-light-warning" : "badge-light")
        .text(item.openTicketCount)
    );
    $cells.eq(5).addClass("text-center").append(
      item.isActive
        ? '<span class="badge badge-light-success">فعال</span>'
        : '<span class="badge badge-light-secondary">غیرفعال</span>'
    );

    var $editBtn = $(
      '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-primary me-1" title="ویرایش">' +
        '<i class="ki-duotone ki-pencil fs-2"><span class="path1"></span><span class="path2"></span></i></button>'
    ).on("click", function () {
      window.topicPage.openEdit(item.id);
    });

    var $delBtn = $(
      '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-danger" title="حذف">' +
        '<i class="ki-duotone ki-trash fs-2"><span class="path1"></span><span class="path2"></span><span class="path3"></span><span class="path4"></span><span class="path5"></span></i></button>'
    ).on("click", function () {
      window.topicPage.openDelete(item.id, item.title);
    });

    $cells.eq(6).addClass("text-end nowrap-cell").append($editBtn, $delBtn);
  }

  function initTopicPage() {
    AdminTable.clientFilter(
      "kt_support_topics_table",
      function () {
        return picker ? picker.conditions() : [];
      },
      function () {
        return picker ? picker.fields() : [];
      }
    );

    AdminTable.modalSelect2($("#topicPriority"), {
      dropdownParent: $("#kt_modal_topic"),
      allowClear: false,
      minimumResultsForSearch: Infinity,
      containerCssClass: "kt-filter-select2",
      dropdownCssClass: "kt-filter-select2",
    });

    window.topicPage = AdminCrud.createPage({
      table: {
        selector: "#kt_support_topics_table",
        options: $.extend(true, AdminCrud.rowReorderOptions(), {
          searching: false,
          ajax: {
            url: "?handler=Rows&departmentId=" + encodeURIComponent(deptId()),
            dataSrc: "data",
          },
          columns: [
            { data: null, defaultContent: "", orderable: false },
            { data: "displayOrder", defaultContent: "" },
            { data: "title", defaultContent: "" },
            { data: "priority", defaultContent: "" },
            { data: "openTicketCount", defaultContent: "" },
            { data: "isActive", defaultContent: "" },
            { data: null, defaultContent: "", orderable: false },
          ],
          columnDefs: [
            { orderable: false, targets: [0, 1, 6] },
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
        id: "kt_modal_topic",
        titleEl: "#topicModalTitle",
        submitBtn: "topicSubmitBtn",
      },
      deleteModal: {
        id: "kt_modal_topic_delete",
        nameEl: "#deleteTopicTitle",
      },
      texts: {
        createTitle: "افزودن موضوع جدید",
        editTitle: "ویرایش موضوع",
        created: "موضوع با موفقیت ایجاد شد.",
        updated: "موضوع با موفقیت ویرایش شد.",
        deleted: "موضوع به سطل آشغال منتقل شد.",
      },
      loadItem: function (id) {
        return rowsById[id] || null;
      },
      fillForm: function (item) {
        $("#topicTitle").val(item ? item.title : "");
        $("#topicPriority")
          .val(item ? String(item.priority) : "2")
          .trigger("change.select2");
        $("#topicDisplayOrder").val(
          item
            ? window.topicReorder.orderOf(item.id, item.displayOrder)
            : window.topicReorder.getNextOrder()
        );
        $("#topicIsActive").prop("checked", item ? !!item.isActive : true);
      },
      getData: function () {
        return {
          title: $.trim($("#topicTitle").val()),
          priority: Number($("#topicPriority").val()) || 2,
          displayOrder: Number($("#topicDisplayOrder").val()) || 0,
          isActive: $("#topicIsActive").is(":checked"),
        };
      },
      validate: function () {
        var errs = [];
        if (!$.trim($("#topicTitle").val())) errs.push("عنوان موضوع الزامی است.");
        return errs;
      },
      onSubmit: function (data, mode) {
        var payload = {
          departmentId: deptId(),
          title: data.title,
          priority: data.priority,
          displayOrder: data.displayOrder,
          isActive: data.isActive,
        };
        if (mode === "edit") payload.id = data.id;
        return postForm(mode === "create" ? "Create" : "Update", payload).done(function () {
          window.topicPage.table.ajax.reload(null, false);
        });
      },
      onDelete: function (id) {
        var btn = document.getElementById("topicDeleteConfirmBtn");
        if (btn) {
          btn.setAttribute("data-kt-indicator", "on");
          btn.disabled = true;
        }
        return postForm("Delete", { id: id })
          .done(function () {
            delete rowsById[id];
            window.topicPage.table.ajax.reload(null, false);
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
    window.topicReorder = AdminCrud.bindRowReorder(window.topicPage.table, {
      badge: ".topic-order",
      orderCol: 1,
      logLabel: "Reorder support topics",
      successMsg: "ترتیب موضوعات با موفقیت ذخیره شد.",
      onSave: saveOrder,
    });
    // Rows arrive asynchronously, so renumber after every draw.
    window.topicPage.table.on("draw.dt", function () {
      window.topicReorder.renumber();
    });
    //#endregion
  }

  $(function () {
    picker = AdminTable.filterPicker({
      fieldEl: "#filterField",
      operatorEl: "#filterOperator",
      valueWrapEl: "#filterValueWrap",
      chipsEl: "#filterChips",
      fieldsUrl: "?handler=Fields&departmentId=" + encodeURIComponent(deptId()),
      onChange: redrawTopicsTable,
    });

    picker.load().always(function () {
      initTopicPage();
    });
  });
})(window, jQuery);
