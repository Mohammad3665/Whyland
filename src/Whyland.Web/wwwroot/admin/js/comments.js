//#region Comments Page Scripts
/**
 * Admin "Comments" list page: moderates the comments written on courses and blog posts. Built on the
 * shared AdminCrud module (admin-crud.js) and AdminTable (admin-table.js), wired to Razor Page handlers:
 *   GET  ?handler=Rows            → JSON rows (supports generic filter conditions)
 *   GET  ?handler=Fields          → filterable columns and operators for the generic picker
 *   GET  ?handler=Details&id=...  → one comment in full for the modal
 *   POST ?handler=Delete          → form-encoded delete (id)
 * POSTs carry the antiforgery token rendered by @Html.AntiForgeryToken().
 */

var commentsTable;
var deleteState = { id: null };
var picker;

/** Reads the antiforgery token rendered by @Html.AntiForgeryToken(). */
function commentsCsrfToken() {
  return $('input[name="__RequestVerificationToken"]').val();
}

//#region Filter Kinds & Picker
var commentFilterKinds = {
  commentTargetType: {
    fill: function ($select) {
      $select.append($("<option>").val("").text("انتخاب نوع..."));
      $select.append($("<option>").val("Course").text("دوره"));
      $select.append($("<option>").val("Blog").text("مقاله"));
    },
    label: function (field, value) {
      if (value === "Course") return "دوره";
      if (value === "Blog") return "مقاله";
      return value;
    },
  },
};

function activeConditions() {
  return picker ? picker.conditions() : [];
}

function loadFields() {
  picker = AdminTable.filterPicker({
    fieldEl: "#filterField",
    operatorEl: "#filterOperator",
    valueWrapEl: "#filterValueWrap",
    chipsEl: "#filterChips",
    kinds: commentFilterKinds,
    onChange: refreshCommentRows,
  });

  return picker.load();
}

function addFilterCondition() {
  if (picker) picker.add();
}

function clearFilterConditions() {
  if (picker) picker.clear();
}
//#endregion

//#region Rendering
/** Formats a UTC timestamp as a localized Persian date. */
function commentDate(value) {
  var date = new Date(value);
  return isNaN(date.getTime()) ? "" : date.toLocaleDateString("fa-IR");
}

/** Formats a UTC timestamp as a localized Persian date and time. */
function commentDateTime(value) {
  if (!value) return "—";
  var date = new Date(value);
  return isNaN(date.getTime()) ? "—" : date.toLocaleString("fa-IR");
}

/** The public URL of the page a comment belongs to. */
function commentTargetUrl(comment) {
  if (comment.courseSlug) return "/courses/" + encodeURIComponent(comment.courseSlug);
  if (comment.blogPostSlug) return "/blog/" + encodeURIComponent(comment.blogPostSlug);
  return null;
}

/**
 * Builds one <tr>: the type badge, the linked target, one clamped line of the comment, the author,
 * the date and the row actions. Every value is inserted with .text() so comment text can never
 * become markup.
 */
function buildCommentRow(comment) {
  var isCourse = comment.courseId !== null && comment.courseId !== undefined;
  var targetLabel = isCourse ? comment.courseName : comment.blogPostTitle;

  var $row = $(
    '<tr><td class="dtr-control-col"></td>' +
      '<td class="text-center"></td>' +
      "<td></td>" +
      "<td></td>" +
      "<td></td>" +
      '<td class="text-start nowrap-cell"></td>' +
      '<td class="text-start nowrap-cell"></td>' +
      "</tr>",
  );

  $row.attr("data-id", comment.id).attr("data-type", isCourse ? "course" : "blog");

  var cells = $row.find("td");

  $(cells[1]).append(
    $(
      '<span class="badge badge-light-' +
        (isCourse ? "primary" : "info") +
        '">',
    ).text(isCourse ? "دوره" : "مقاله"),
  );

  var targetUrl = commentTargetUrl(comment);
  var $target = $('<span class="comment-target-clamp">')
    .text(targetLabel || "—")
    .attr("title", targetLabel || "");
  $(cells[2]).append(
    targetUrl
      ? $("<a>")
          .attr("href", targetUrl)
          .attr("target", "_blank")
          .attr("rel", "noopener")
          .addClass("text-gray-800 fw-bold text-hover-primary")
          .append($target)
      : $target,
  );

  var firstLine = (comment.body || "").replace(/\s+/g, " ").trim();
  $(cells[3])
    .append(
      $('<span class="comment-clamp text-gray-700">')
        .text(firstLine)
        .attr("title", firstLine),
    );

  $(cells[4]).append(
    $('<span class="comment-clamp text-gray-800">')
      .text(comment.authorName)
      .attr("title", comment.authorName),
  );

  $(cells[5])
    .attr("data-order", comment.createdAt)
    .append($('<span class="text-gray-600">').text(commentDate(comment.createdAt)));

  var $details = $(
    '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-info me-1" title="جزئیات">',
  ).append(
    '<i class="ki-duotone ki-eye fs-2"><span class="path1"></span><span class="path2"></span></i>',
  );
  $details.on("click", function () {
    openCommentDetails(comment.id);
  });

  var $delete = $(
    '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-danger" title="حذف">',
  ).append(
    '<i class="ki-duotone ki-trash fs-2"><span class="path1"></span><span class="path2"></span><span class="path3"></span><span class="path4"></span><span class="path5"></span></i>',
  );
  $delete.on("click", function () {
    openCommentDelete(comment.id, comment.authorName);
  });

  $(cells[6]).append($details, $delete);

  return $row[0];
}

/** Fetches every row from ?handler=Rows with active filter conditions. */
function loadCommentRows() {
  var active = activeConditions();
  var params = { Length: "10000", Start: "0" };
  for (var i = 0; i < active.length; i++) {
    params["Filters[" + i + "].Property"] = active[i].property;
    params["Filters[" + i + "].Operator"] = active[i].operator;
    params["Filters[" + i + "].Value"] = active[i].value;
  }

  return $.getJSON(location.pathname + "?handler=Rows", params).then(function (res) {
    var data = (res && res.data) || [];
    var nodes = [];
    for (var i = 0; i < data.length; i++) nodes.push(buildCommentRow(data[i]));
    return nodes;
  });
}

/** Reloads from the server; used after a filter change or delete. */
function refreshCommentRows() {
  return loadCommentRows().then(function (rows) {
    $("#kt_comments_table tbody").empty().append(rows);
    if (commentsTable) {
      commentsTable.clear();
      commentsTable.rows.add(rows).draw();
    }
  });
}
//#endregion

//#region Details Modal
/** Reads one comment in full and fills the read-only modal. */
function openCommentDetails(id) {
  $.getJSON(location.pathname, { handler: "Details", id: id })
    .done(function (res) {
      if (!res || !res.isSuccess) {
        toastr.error((res && res.message) || "خطا در دریافت جزئیات دیدگاه.", "خطا");
        return;
      }

      var comment = res.data;
      var isCourse = comment.courseId !== null && comment.courseId !== undefined;
      var target = isCourse ? comment.courseName : comment.blogPostTitle;

      $("#details-comment-id").text(comment.id);
      $("#details-comment-type").text(isCourse ? "دوره" : "مقاله");
      $("#details-comment-author").text(comment.authorName);
      $("#details-comment-created").text(commentDateTime(comment.createdAt));
      $("#details-comment-target").text(target || "—");
      $("#details-comment-body").text(comment.body);

      if (comment.parentId) {
        $("#details-comment-parent").text("#" + comment.parentId);
        $("#details-comment-parent-row").removeClass("d-none");
      } else {
        $("#details-comment-parent").text("");
        $("#details-comment-parent-row").addClass("d-none");
      }

      AdminCrud.Utils.showModal("kt_modal_comment_details");
    })
    .fail(function () {
      toastr.error("خطا در دریافت جزئیات دیدگاه.", "خطا");
    });
}
//#endregion

//#region Delete
/** Opens the confirmation modal for one comment. */
function openCommentDelete(id, authorName) {
  deleteState.id = id;
  $("#delete-comment-author").text(authorName || "");
  AdminCrud.Utils.showModal("kt_modal_delete_comment");
}

/** Sends the delete to ?handler=Delete and refreshes the table. */
function confirmCommentDelete() {
  if (!deleteState.id) return;

  var $button = $("#kt_modal_delete_comment_submit");
  $button.attr("data-kt-indicator", "on").prop("disabled", true);

  $.post({
    url: location.pathname + "?handler=Delete",
    data: { id: deleteState.id },
    headers: { RequestVerificationToken: commentsCsrfToken() },
  })
    .done(function (res) {
      if (res && res.isSuccess) {
        toastr.success("دیدگاه با موفقیت حذف شد.", "موفق");
        AdminCrud.Utils.hideModal("kt_modal_delete_comment");
        refreshCommentRows();
      } else {
        toastr.error((res && res.message) || "خطا در حذف دیدگاه.", "خطا");
      }
    })
    .fail(function (xhr) {
      var message =
        xhr && xhr.responseJSON && xhr.responseJSON.message
          ? xhr.responseJSON.message
          : "خطا در حذف دیدگاه.";
      toastr.error(message, "خطا");
    })
    .always(function () {
      $button.removeAttr("data-kt-indicator").prop("disabled", false);
      deleteState.id = null;
    });
}
//#endregion

//#region Boot
$(function () {
  $("#kt_modal_delete_comment_submit").on("click", confirmCommentDelete);

  $.when(loadFields(), loadCommentRows())
    .done(function (fieldsRes, rows) {
      $("#kt_comments_table tbody").append(rows);
    })
    .fail(function () {
      toastr.error("خطا در دریافت اطلاعات دیدگاه‌ها.", "خطا");
    })
    .always(function () {
      commentsTable = AdminCrud.createTable("#kt_comments_table", {
        order: [],
        columnDefs: [
          { orderable: false, targets: [0, 6] },
          { className: "dtr-control", targets: 0 },
          { className: "min-tablet", targets: [1, 5, 6] },
        ],
      });
    });
});
//#endregion
