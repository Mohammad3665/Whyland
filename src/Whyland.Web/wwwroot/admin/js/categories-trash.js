//#region Category Trash Page Scripts
/**
 * Admin «سطل اشغال دسته‌بندی‌ها» page: the same table, filter picker and details modal as the live
 * category listing, restricted to the soft-deleted rows. Built on the shared modules:
 *   GET  ?handler=Rows        → JSON rows (deleted only, with their deletion stamp)
 *   GET  ?handler=Fields      → the filterable columns and their operators
 *   GET  ?handler=UserOptions → the accounts, for the author filters
 *   POST ?handler=Restore     → clears the deletion stamp (id)
 *   POST ?handler=Purge       → permanently deletes the row (id)
 */

var rowsList = [];
var rowsById = {};
var picker;
var table;

//#region Server Connectivity
function activeConditions() {
  return picker ? picker.conditions() : [];
}

function restoreCategory(id, name) {
  AdminTrash.openRestore(id, name);
}

function purgeCategory(id, name) {
  AdminTrash.openPurge(id, name);
}
//#endregion

//#region Filter Picker
function loadFields() {
  picker = AdminTable.filterPicker({
    fieldEl: "#filterField",
    operatorEl: "#filterOperator",
    valueWrapEl: "#filterValueWrap",
    chipsEl: "#filterChips",
    onChange: refreshRows,
  });

  return picker.load();
}

function addFilterCondition() {
  picker.add();
}

function clearFilterConditions() {
  picker.clear();
}
//#endregion

//#region Row Rendering
function buildRow(cat) {
  var $row = $(
    '<tr><td class="dtr-control-col"></td>' +
      '<td class="text-center"></td>' +
      "<td></td>" +
      "<td></td>" +
      "<td></td>" +
      '<td class="text-center"></td>' +
      "<td></td>" +
      '<td class="text-end nowrap-cell"></td>' +
      "</tr>",
  );

  $row.attr("data-id", cat.id);

  var cells = $row.find("td");

  $(cells[1]).append($('<span class="badge badge-light-secondary">').text(cat.displayOrder));
  $(cells[2]).append($('<span class="text-gray-800 fw-bold">').text(cat.name));
  $(cells[3]).append($('<span class="text-gray-600">').text(cat.latinName));
  $(cells[4]).append(
    cat.parentName
      ? $('<span class="badge badge-light-info">').text(cat.parentName)
      : $('<span class="text-muted">').text("—"),
  );

  $(cells[5]).append(
    $('<span class="badge badge-light-' + (cat.isActive ? "success" : "danger") + '">').text(
      cat.isActive ? "فعال" : "غیرفعال",
    ),
  );

  $(cells[6]).append(
    $('<span class="text-gray-600">').text(AdminTable.faDateTime(cat.deletedAt)),
  );

  var $details = $(
    '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-info me-1" title="جزئیات">',
  ).append(
    '<i class="ki-duotone ki-eye fs-2"><span class="path1"></span><span class="path2"></span></i>',
  );
  $details.on("click", function () {
    openDetailsModal(cat.id);
  });

  var $restore = $(
    '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-primary me-1" title="بازگردانی">',
  ).append(
    '<i class="ki-duotone ki-arrows-circle fs-2"><span class="path1"></span><span class="path2"></span></i>',
  );
  $restore.on("click", function () {
    restoreCategory(cat.id, cat.name);
  });

  var $purge = $(
    '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-danger" title="حذف دائمی">',
  ).append(
    '<i class="ki-duotone ki-trash fs-2"><span class="path1"></span><span class="path2"></span><span class="path3"></span><span class="path4"></span><span class="path5"></span></i>',
  );
  $purge.on("click", function () {
    purgeCategory(cat.id, cat.name);
  });

  $(cells[7]).append($details, $restore, $purge);

  return $row[0];
}

function loadRows() {
  var active = activeConditions();
  var params = {};
  for (var i = 0; i < active.length; i++) {
    params["Filters[" + i + "].Property"] = active[i].property;
    params["Filters[" + i + "].Operator"] = active[i].operator;
    params["Filters[" + i + "].Value"] = active[i].value;
  }

  return $.getJSON(location.pathname + "?handler=Rows", params).then(function (res) {
    var data = (res && res.data) || [];
    var nodes = [];

    rowsList = data;
    rowsById = {};
    for (var i = 0; i < data.length; i++) {
      rowsById[data[i].id] = data[i];
      nodes.push(buildRow(data[i]));
    }

    return nodes;
  });
}

function refreshRows() {
  return loadRows().then(function (rows) {
    $("#kt_category_trash_table tbody").empty().append(rows);
    table.clear();
    table.rows.add(rows).draw();
  });
}
//#endregion

//#region Details Modal
function setDetails(selector, value) {
  $(selector).text(value === null || value === undefined || value === "" ? "—" : value);
}

function openDetailsModal(id) {
  var cat = rowsById[id];
  if (!cat) return;

  setDetails("#ctd-name", cat.name);
  setDetails("#ctd-latin-name", cat.latinName);
  setDetails("#ctd-latin-name-full", cat.latinName);
  setDetails("#ctd-display-order", cat.displayOrder);
  setDetails("#ctd-parent", cat.parentName);
  setDetails("#ctd-status", cat.isActive ? "فعال" : "غیرفعال");
  setDetails("#ctd-id", cat.id);
  setDetails("#ctd-created-at", AdminTable.faDateTime(cat.createdAt));
  setDetails("#ctd-created-by", cat.createdByName);
  setDetails("#ctd-updated-at", AdminTable.faDateTime(cat.updatedAt));
  setDetails("#ctd-updated-by", cat.updatedByName);
  setDetails("#ctd-deleted-at", AdminTable.faDateTime(cat.deletedAt));
  setDetails("#ctd-deleted-by", cat.deletedByName);

  $("#ctd-restore")
    .off("click")
    .on("click", function () {
      AdminCrud.Utils.hideModal("kt_modal_category_trash_details");
      restoreCategory(cat.id, cat.name);
    });

  AdminCrud.Utils.showModal("kt_modal_category_trash_details");
}
//#endregion

//#region Boot
function initTable() {
  table = AdminCrud.createTable("#kt_category_trash_table", {
    // The generic picker is the search/filter UI and it queries the server.
    searching: false,
    ordering: false,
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
      { orderable: false, targets: [0, 7] },
      { className: "min-tablet", targets: [2, 3, 4, 5, 6, 7] },
      { className: "dtr-control", targets: 0 },
    ],
  });
}

$(function () {
  AdminTrash.init({
    restoreHandler: "Restore",
    purgeHandler: "Purge",
    restoredMessage: "دسته‌بندی با موفقیت بازگردانی شد.",
    purgedMessage: "دسته‌بندی برای همیشه حذف شد.",
    onChanged: refreshRows,
  });

  loadFields()
    .fail(function () {
      toastr.error("خطا در دریافت فیلدهای قابل فیلتر.", "خطا");
    })
    .always(function () {
      loadRows()
        .then(function (rows) {
          $("#kt_category_trash_table tbody").append(rows);
          initTable();
        })
        .fail(function () {
          initTable();
          toastr.error("خطا در دریافت لیست سطل اشغال.", "خطا");
        });
    });
});
//#endregion
