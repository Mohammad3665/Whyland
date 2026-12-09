/* =========================================================
 * admin-trash-table.js — shared trash table of every entity
 * Dependencies: jQuery, DataTables, toastr, admin-crud.js, admin-table.js, admin-trash.js
 *
 * A trash page is the live listing with two differences: only soft-deleted rows are shown, the
 * «تاریخ ایجاد» column is replaced by «تاریخ حذف», and the row actions are details / restore /
 * purge. Everything else — the filter picker, the client-side filtering and the details modal —
 * is the same on every entity, so it lives here and a page only declares its columns.
 * ========================================================= */
(function (window, $) {
  "use strict";

  function asText(value) {
    return value === null || value === undefined || value === "" ? "—" : String(value);
  }

  function faNumber(value) {
    return Number(value || 0).toLocaleString("fa-IR");
  }

  function faDateTime(value) {
    return value ? AdminTable.faDateTime(value) : "—";
  }

  function buildCell(column, row) {
    var cell = $("<td>");
    var value = column.render ? column.render(row) : row[column.property];

    if (value && (value.jquery || value.nodeType)) {
      cell.append(value);
    } else if (value && typeof value === "object") {
      if (value.html !== undefined) cell.append(value.html);
      else cell.append($("<span>").text(asText(value.text)));
    } else {
      cell.append($("<span>").text(asText(value)));
    }

    if (column.align) cell.addClass("text-" + column.align);
    return cell;
  }

  function init(cfg) {
    var rows = [];
    var rowsById = {};
    var picker = null;
    var table = null;

    var labels = cfg.labels || {};

    function conditions() {
      return picker ? picker.conditions() : [];
    }

    function refresh() {
      return loadRows().then(function (nodes) {
        $("#" + cfg.tableId + " tbody").empty().append(nodes);
        table.clear();
        table.rows.add(nodes).draw();
      });
    }

    function actionsCell(row) {
      // The actions stay on one line: without nowrap the narrow last column wraps them, and a flex
      // row keeps the circles aligned whatever their content.
      var cell = $('<td class="text-start nowrap-cell">');
      var group = $('<div class="d-flex align-items-center gap-2">');

      var details = $(
        '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-info" title="جزئیات">',
      ).append(
        '<i class="ki-duotone ki-eye fs-2"><span class="path1"></span><span class="path2"></span><span class="path3"></span></i>',
      );
      details.on("click", function () {
        openDetails(row);
      });

      var restore = $(
        '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-primary" title="بازگردانی">',
      ).append(
        '<i class="ki-duotone ki-arrows-circle fs-2"><span class="path1"></span><span class="path2"></span></i>',
      );
      restore.on("click", function () {
        AdminTrash.openRestore(row.id, rowDisplayName(row));
      });

      var purge = $(
        '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-danger" title="حذف دائمی">',
      ).append(
        '<i class="ki-duotone ki-trash fs-2"><span class="path1"></span><span class="path2"></span><span class="path3"></span><span class="path4"></span><span class="path5"></span></i>',
      );
      purge.on("click", function () {
        AdminTrash.openPurge(row.id, rowDisplayName(row));
      });

      return cell.append(group.append(details, restore, purge));
    }

    function rowDisplayName(row) {
      if (cfg.displayName) return cfg.displayName(row);
      return (row && (row.title || row.name || row.subject || row.code)) || "";
    }

    function buildRow(row) {
      var tr = $("<tr>");
      tr.append('<td class="dtr-control-col"></td>');

      for (var i = 0; i < cfg.columns.length; i++)
        tr.append(buildCell(cfg.columns[i], row));

      tr.append(actionsCell(row));
      tr.attr("data-id", row.id).data("entity", cfg.mapEntity ? cfg.mapEntity(row) : row);
      return tr[0];
    }

    function loadRows() {
      return $.getJSON(cfg.rowsUrl).then(function (res) {
        // A handler may return the flat array or the DataTable envelope; both are accepted.
        var data = Array.isArray(res) ? res : (res && res.data) || [];
        var nodes = [];

        rows = data;
        rowsById = {};
        for (var i = 0; i < data.length; i++) {
          rowsById[data[i].id] = data[i];
          nodes.push(buildRow(data[i]));
        }
        return nodes;
      });
    }

    function fillDetails(row) {
      var fieldList = cfg.detailsFields || [];
      var body = $("#trash-details-body").empty();

      fieldList.forEach(function (field) {
        var value = field.value ? field.value(row) : row[field.property];
        var tr = $("<tr>")
          .append($('<td class="text-muted w-200px">').text(field.label))
          .append($("<td>").text(asText(value)));
        body.append(tr);
      });

      if (cfg.deletedFields !== false) {
        body.append(
          $("<tr>")
            .append($('<td class="text-muted w-200px">').text("تاریخ حذف"))
            .append($("<td>").text(faDateTime(row.deletedAt))),
        );
        body.append(
          $("<tr>")
            .append($('<td class="text-muted w-200px">').text("کاربر حذف‌کننده"))
            .append($("<td>").text(asText(row.deletedByName)).attr("dir", "rtl")),
        );
      }
    }

    function openDetails(row) {
      $("#trash-details-title").text(
        cfg.detailsTitle ? cfg.detailsTitle(row) : labels.detailsTitle || "جزئیات",
      );
      fillDetails(row);

      $("#trash-details-restore")
        .off("click")
        .on("click", function () {
          AdminCrud.Utils.hideModal("kt_modal_trash_details");
          AdminTrash.openRestore(row.id, rowDisplayName(row));
        });

      AdminCrud.Utils.showModal("kt_modal_trash_details");
    }

    function initTable() {
      table = AdminCrud.createTable("#" + cfg.tableId, {
        searching: false,
        ordering: true,
        pageLength: 10,
        order: [],
        responsive: {
          breakpoints: [
            { name: "desktop", width: 1260 },
            { name: "tablet-l", width: 960 },
            { name: "tablet", width: 930 },
            { name: "phone", width: 576 },
          ],
        },
        columnDefs: [
          { orderable: false, targets: [0, cfg.columns.length + 1] },
          { className: "dtr-control", targets: 0 },
        ],
      });

      AdminTable.clientFilter(
        cfg.tableId,
        conditions,
        function () {
          return picker ? picker.fields() : [];
        },
      );
    }

    function bootPicker() {
      picker = AdminTable.filterPicker({
        fieldEl: "#filterField",
        operatorEl: "#filterOperator",
        valueWrapEl: "#filterValueWrap",
        chipsEl: "#filterChips",
        fieldsUrl: cfg.fieldsUrl,
        kinds: cfg.kinds,
        onChange: function () {
          if (table) table.draw(false);
        },
      });

      return picker.load().then(null, function () {
        toastr.error("خطا در دریافت فیلدهای فیلتر.", "خطا");
        return null;
      });
    }

    AdminTrash.init({
      restoreHandler: cfg.restoreHandler || "Restore",
      purgeHandler: cfg.purgeHandler || "Purge",
      restoredMessage: labels.restoredMessage,
      purgedMessage: labels.purgedMessage,
      onChanged: function () {
        refresh();
      },
    });

    window.addFilterCondition = function () {
      if (picker) picker.add();
    };
    window.clearFilterConditions = function () {
      if (picker) picker.clear();
    };
    window.faNumber = faNumber;

    $.when(loadRows(), bootPicker())
      .done(function (nodes) {
        $("#" + cfg.tableId + " tbody").append(nodes);
        initTable();
        if (conditions().length) table.draw(false);
      })
      .fail(function () {
        initTable();
        toastr.error(labels.loadFailed || "خطا در دریافت لیست سطل اشغال.", "خطا");
      });
  }

  window.AdminTrashTable = { init: init, faNumber: faNumber, faDateTime: faDateTime };
})(window, jQuery);
