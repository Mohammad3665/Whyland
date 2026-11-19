//#region Blog Post Trash Page Scripts
/**
 * Admin «سطل اشغال مقالات» page: the same table, filter picker and details modal as the live post
 * listing, restricted to the soft-deleted rows.
 *   GET  ?handler=Rows        → JSON rows (deleted only, with their deletion stamp)
 *   GET  ?handler=Fields      → the filterable columns and their operators
 *   GET  ?handler=FormOptions → the blog taxonomy and authors, for the two page-specific filters
 *   POST ?handler=Restore     → clears the deletion stamp (id)
 *   POST ?handler=Purge       → permanently deletes the row and its image (id)
 */

var rowsList = [];
var rowsById = {};
var picker;
var table;
var formOptions = { categories: [], authors: [] };

// The visibility enum is stored by value; the row carries its name, and the badge reads that.
var STATUS_BADGES = {
  Draft: { modifier: "secondary", text: "پیش‌نویس" },
  Published: { modifier: "success", text: "منتشر شده" },
  Hidden: { modifier: "dark", text: "مخفی" },
};

function activeConditions() {
  return picker ? picker.conditions() : [];
}

function restorePost(id, title) {
  AdminTrash.openRestore(id, title);
}

function purgePost(id, title) {
  AdminTrash.openPurge(id, title);
}

//#region Filter Options
function loadFormOptions() {
  return $.getJSON(AdminTable.handlerUrl("FormOptions")).then(function (res) {
    if (!res || !res.isSuccess || !res.data) {
      return $.Deferred().reject({ responseJSON: res }).promise();
    }

    formOptions = {
      categories: res.data.categories || [],
      authors: res.data.authors || [],
    };
    return formOptions;
  });
}

function categoryLabel(category) {
  var prefix = "";
  for (var i = 1; i < (category.depth || 1); i++) prefix += "— ";
  return prefix + category.name + (category.isActive ? "" : " (غیرفعال)");
}

function authorName(author) {
  return author.name || "—";
}

function splitIds(value) {
  return String(value || "")
    .split(",")
    .map(function (id) {
      return id.trim();
    })
    .filter(Boolean);
}

function namesFor(options, value, labelOf) {
  var byId = {};
  options.forEach(function (option) {
    byId[String(option.id)] = labelOf(option);
  });

  return splitIds(value)
    .map(function (id) {
      return byId[id] || id;
    })
    .join("، ");
}

/** The two post-specific picker kinds, fed by the same option lists the live page uses. */
var blogFilterKinds = {
  blogCategory: {
    fill: function ($select) {
      if (!$select.prop("multiple")) {
        $select.append($("<option>").val("").text("انتخاب دسته‌بندی..."));
      }
      formOptions.categories.forEach(function (category) {
        $select.append($("<option>").val(category.id).text(categoryLabel(category)));
      });
    },
    label: function (field, value) {
      return namesFor(formOptions.categories, value, function (category) {
        return category.name;
      });
    },
  },
  blogAuthor: {
    fill: function ($select) {
      if (!$select.prop("multiple")) {
        $select.append($("<option>").val("").text("انتخاب نویسنده..."));
      }
      formOptions.authors.forEach(function (author) {
        $select.append($("<option>").val(author.id).text(authorName(author)));
      });
    },
    label: function (field, value) {
      return namesFor(formOptions.authors, value, authorName);
    },
  },
};
//#endregion

//#region Filter Picker
function loadFields() {
  picker = AdminTable.filterPicker({
    fieldEl: "#filterField",
    operatorEl: "#filterOperator",
    valueWrapEl: "#filterValueWrap",
    chipsEl: "#filterChips",
    kinds: blogFilterKinds,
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
function buildRow(post) {
  var $row = $(
    '<tr><td class="text-center"></td>' +
      '<td class="dtr-control-col"></td>' +
      '<td class="text-center"></td>' +
      "<td></td>" +
      "<td></td>" +
      "<td></td>" +
      '<td class="text-center"></td>' +
      "<td></td>" +
      '<td class="text-end nowrap-cell"></td>' +
      "</tr>",
  );

  $row.attr("data-id", post.id);

  var cells = $row.find("td");

  $(cells[0]).append($('<span class="badge badge-light-secondary">').text(post.displayOrder));

  var $image = $("<div class='symbol symbol-45px symbol-2by3'>");
  if (post.thumbnailUrl || post.imageUrl) {
    $image.append($("<img>").attr("src", post.thumbnailUrl || post.imageUrl).attr("alt", post.title));
  } else {
    $image.append(
      $("<div class='symbol-label bg-light-primary text-primary'>").append(
        '<i class="ki-duotone ki-picture fs-2"><span class="path1"></span><span class="path2"></span></i>',
      ),
    );
  }
  $(cells[2]).append($image);

  $(cells[3]).append($('<span class="text-gray-800 fw-bold">').text(post.title));
  $(cells[4]).append($('<span class="text-gray-600">').text(post.authorName || "—"));
  $(cells[5]).append(
    post.categoryName
      ? $('<span class="badge badge-light-info">').text(post.categoryName)
      : $('<span class="text-muted">').text("—"),
  );

  var status = STATUS_BADGES[post.displayStatus] || STATUS_BADGES.Draft;
  $(cells[6]).append(AdminTable.badge(status.modifier, status.text));

  $(cells[7]).append(
    $('<span class="text-gray-600">').text(AdminTable.faDateTime(post.deletedAt)),
  );

  var $details = $(
    '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-info me-1" title="جزئیات">',
  ).append(
    '<i class="ki-duotone ki-eye fs-2"><span class="path1"></span><span class="path2"></span></i>',
  );
  $details.on("click", function () {
    openDetailsModal(post.id);
  });

  var $restore = $(
    '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-primary me-1" title="بازگردانی">',
  ).append(
    '<i class="ki-duotone ki-arrows-circle fs-2"><span class="path1"></span><span class="path2"></span></i>',
  );
  $restore.on("click", function () {
    restorePost(post.id, post.title);
  });

  var $purge = $(
    '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-danger" title="حذف دائمی">',
  ).append(
    '<i class="ki-duotone ki-trash fs-2"><span class="path1"></span><span class="path2"></span><span class="path3"></span><span class="path4"></span><span class="path5"></span></i>',
  );
  $purge.on("click", function () {
    purgePost(post.id, post.title);
  });

  $(cells[8]).append($details, $restore, $purge);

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
    $("#kt_blog_post_trash_table tbody").empty().append(rows);
    table.clear();
    table.rows.add(rows).draw();
  });
}
//#endregion

//#region Details Modal
function setDetails(selector, value) {
  $(selector).text(value === null || value === undefined || value === "" ? "—" : value);
}

function actorText(name, id) {
  if (name && id) return name + " (" + id + ")";
  return name || id || "—";
}

function openDetailsModal(id) {
  var post = rowsById[id];
  if (!post) return;

  var status = STATUS_BADGES[post.displayStatus] || STATUS_BADGES.Draft;

  setDetails("#bptd-title", post.title);
  setDetails("#bptd-slug", post.slug);
  setDetails("#bptd-short-description", post.shortDescription);
  setDetails("#bptd-category", post.categoryName);
  setDetails("#bptd-author", actorText(post.authorName, post.authorId));
  setDetails("#bptd-display-order", post.displayOrder);
  $("#bptd-status").empty().append(AdminTable.badge(status.modifier, status.text));
  setDetails("#bptd-id", post.id);
  setDetails("#bptd-created-at", AdminTable.faDateTime(post.createdAt));
  setDetails("#bptd-created-by", actorText(post.createdByName, post.createdBy));
  setDetails("#bptd-updated-at", AdminTable.faDateTime(post.updatedAt));
  setDetails("#bptd-updated-by", actorText(post.updatedByName, post.updatedBy));
  setDetails("#bptd-deleted-at", AdminTable.faDateTime(post.deletedAt));
  setDetails("#bptd-deleted-by", post.deletedByName);

  $("#bptd-restore")
    .off("click")
    .on("click", function () {
      AdminCrud.Utils.hideModal("kt_modal_blog_post_trash_details");
      restorePost(post.id, post.title);
    });

  AdminCrud.Utils.showModal("kt_modal_blog_post_trash_details");
}
//#endregion

//#region Boot
function initTable() {
  table = AdminCrud.createTable("#kt_blog_post_trash_table", {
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
      { orderable: false, targets: [1, 8] },
      { className: "min-tablet", targets: [2, 3, 4, 5, 6, 7, 8] },
      { className: "dtr-control", targets: 1 },
    ],
  });
}

$(function () {
  AdminTrash.init({
    restoreHandler: "Restore",
    purgeHandler: "Purge",
    restoredMessage: "مقاله با موفقیت بازگردانی شد.",
    purgedMessage: "مقاله برای همیشه حذف شد.",
    onChanged: refreshRows,
  });

  loadFormOptions()
    .fail(function () {
      toastr.error("خطا در دریافت گزینه‌های فیلتر.", "خطا");
    })
    .always(function () {
      loadFields()
        .fail(function () {
          toastr.error("خطا در دریافت فیلدهای قابل فیلتر.", "خطا");
        })
        .always(function () {
          loadRows()
            .then(function (rows) {
              $("#kt_blog_post_trash_table tbody").append(rows);
              initTable();
            })
            .fail(function () {
              initTable();
              toastr.error("خطا در دریافت لیست سطل اشغال.", "خطا");
            });
        });
    });
});
//#endregion
