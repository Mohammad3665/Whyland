//#region Scoped Comments Page Scripts
/**
 * Admin scoped "Comments" moderation table for a single course or blog post. Built on AdminCrud
 * and AdminTable's shared server-side DataTable + generic filter picker pipeline:
 *   GET  ?handler=Rows&<scope>=<id>     → paged, sorted, filtered comment rows
 *   GET  ?handler=Fields                → filterable columns and operators
 *   GET  ?handler=Details&<scope>=<id>  → one comment in full for the details modal
 *   POST ?handler=Delete&<scope>=<id>   → soft-delete one comment and its active replies
 * POSTs carry the antiforgery token rendered by @Html.AntiForgeryToken().
 */

var page;
var picker;
var deleteState = { id: null };

/** Reads the target scope metadata from #kt_comments_table. */
function commentsScope() {
  var $table = $("#kt_comments_table");
  return {
    param: $table.attr("data-scope-param") || "courseId",
    id: $table.attr("data-scope-id") || "",
    targetType: $table.attr("data-target-type") || "هدف",
  };
}

/** Builds a page handler URL that preserves the current target scope query parameter. */
function scopedHandlerUrl(handler) {
  var scope = commentsScope();
  return (
    location.pathname +
    "?handler=" +
    handler +
    "&" +
    encodeURIComponent(scope.param) +
    "=" +
    encodeURIComponent(scope.id)
  );
}

/** Reads the antiforgery token rendered by @Html.AntiForgeryToken(). */
function commentsCsrfToken() {
  return $('input[name="__RequestVerificationToken"]').val();
}

//#region Filter Picker
function activeConditions() {
  return picker ? picker.conditions() : [];
}

function reloadTable() {
  if (page && page.table) page.table.ajax.reload(null, false);
}

function addFilterCondition() {
  if (picker) picker.add();
}

function clearFilterConditions() {
  if (picker) picker.clear();
}
//#endregion

//#region Rendering
/** Formats a UTC timestamp as a localized Persian date and time for modals. */
function commentDateTime(value) {
  return value ? AdminTable.faDateTime(value) || "—" : "—";
}

/**
 * Fills one row of the six-column server-side comments table. Every user value uses .text() so
 * comment content can never become markup.
 */
function fillCommentRow(row, comment) {
  var $cells = $("td", row);
  $cells.eq(0).addClass("dtr-control-col");

  var $kindBadge = comment.parentId
    ? AdminTable.badge("info", "پاسخ به #" + AdminTable.faDigits(comment.parentId))
    : AdminTable.badge("primary", "دیدگاه اصلی");
  $cells.eq(1).addClass("text-center").append($kindBadge);

  var firstLine = (comment.body || "").replace(/\s+/g, " ").trim();
  $cells
    .eq(2)
    .append(
      $('<span class="comment-clamp text-gray-700">')
        .text(firstLine || "—")
        .attr("title", comment.body || ""),
    );

  $cells
    .eq(3)
    .append(
      $('<span class="comment-clamp text-gray-800">')
        .text(comment.authorName || "—")
        .attr("title", comment.authorName || ""),
    );

  $cells
    .eq(4)
    .append($('<span class="text-gray-600">').text(AdminTable.faDate(comment.createdAt)));

  var $details = $(
    '<button type="button" class="btn btn-sm btn-icon btn-bg-light btn-active-color-info me-1" title="جزئیات">',
  ).append(
    '<i class="ki-duotone ki-eye fs-2"><span class="path1"></span><span class="path2"></span><span class="path3"></span></i>',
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

  $cells.eq(5).addClass("text-end nowrap-cell").append($details, $delete);
}
//#endregion

//#region Details Modal
/** Reads one comment in full and populates the read-only details modal. */
function openCommentDetails(id) {
  $.getJSON(scopedHandlerUrl("Details"), { id: id })
    .done(function (res) {
      if (!res || !res.isSuccess) {
        toastr.error((res && res.message) || "خطا در دریافت جزئیات دیدگاه.", "خطا");
        return;
      }

      var scope = commentsScope();
      var comment = res.data;
      var isCourse = comment.courseId !== null && comment.courseId !== undefined;
      var target = isCourse ? comment.courseName : comment.blogPostTitle;

      $("#details-comment-id").text(AdminTable.faDigits(comment.id));
      $("#details-comment-target-label").text(scope.targetType || (isCourse ? "دوره" : "مقاله"));
      $("#details-comment-target").text(target || "—");
      $("#details-comment-author").text(comment.authorName || "—");
      $("#details-comment-created").text(commentDateTime(comment.createdAt));
      $("#details-comment-body").text(comment.body || "");

      if (comment.parentId) {
        $("#details-comment-parent").text("#" + AdminTable.faDigits(comment.parentId));
        $("#details-comment-parent-row").removeClass("d-none");
      } else {
        $("#details-comment-parent").text("");
        $("#details-comment-parent-row").addClass("d-none");
      }

      AdminCrud.Utils.showModal("kt_modal_comment_details");
    })
    .fail(function (xhr) {
      toastr.error(
        AdminTable.serverMessage(xhr, "خطا در دریافت جزئیات دیدگاه."),
        "خطا",
      );
    });
}
//#endregion

//#region Delete
/** Opens the delete confirmation modal for one comment. */
function openCommentDelete(id, authorName) {
  deleteState.id = id;
  $("#delete-comment-author").text(authorName || "");
  AdminCrud.Utils.showModal("kt_modal_delete_comment");
}

/** Sends the soft-delete request and reloads the current table page. */
function confirmCommentDelete() {
  if (!deleteState.id) return;

  var $button = $("#kt_modal_delete_comment_submit");
  $button.attr("data-kt-indicator", "on").prop("disabled", true);

  $.post({
    url: scopedHandlerUrl("Delete"),
    data: { id: deleteState.id },
    headers: { RequestVerificationToken: commentsCsrfToken() },
  })
    .done(function (res) {
      if (res && res.isSuccess) {
        toastr.success("دیدگاه با موفقیت حذف شد.", "موفق");
        AdminCrud.Utils.hideModal("kt_modal_delete_comment");
        reloadTable();
      } else {
        toastr.error((res && res.message) || "خطا در حذف دیدگاه.", "خطا");
      }
    })
    .fail(function (xhr) {
      toastr.error(AdminTable.serverMessage(xhr, "خطا در حذف دیدگاه."), "خطا");
    })
    .always(function () {
      $button.removeAttr("data-kt-indicator").prop("disabled", false);
      deleteState.id = null;
    });
}
//#endregion

//#region Boot
function initPage() {
  page = AdminCrud.createPage({
    table: {
      selector: "#kt_comments_table",
      options: {
        serverSide: true,
        processing: true,
        searching: false,
        order: [],
        pageLength: 10,
        lengthMenu: [10, 25, 50, 100],
        ajax: AdminTable.serverSideAjax({
          url: scopedHandlerUrl("Rows"),
          conditions: activeConditions,
          errorMessage: "خطا در دریافت لیست دیدگاه‌ها.",
        }),
        columns: [
          { data: null, defaultContent: "", name: "", orderable: false },
          { data: null, defaultContent: "", name: "parentId" },
          { data: null, defaultContent: "", name: "body" },
          { data: null, defaultContent: "", name: "authorName" },
          { data: null, defaultContent: "", name: "createdAt" },
          { data: null, defaultContent: "", name: "", orderable: false },
        ],
        columnDefs: [
          { className: "dtr-control", targets: 0 },
          { className: "min-tablet", targets: [1, 4, 5] },
          { orderable: false, targets: [0, 5] },
        ],
        createdRow: fillCommentRow,
      },
    },
    modal: {
      id: "kt_modal_comment_details",
      titleEl: "#details-comment-id",
      submitBtn: "kt_modal_delete_comment_submit",
    },
    deleteModal: {
      id: "kt_modal_delete_comment",
      nameEl: "#delete-comment-author",
    },
    texts: { createTitle: "", editTitle: "", created: "", updated: "", deleted: "" },
    fillForm: function () {},
    getData: function () {
      return {};
    },
  });
}

$(function () {
  $("#kt_modal_delete_comment_submit").on("click", confirmCommentDelete);

  picker = AdminTable.filterPicker({
    fieldEl: "#filterField",
    operatorEl: "#filterOperator",
    valueWrapEl: "#filterValueWrap",
    chipsEl: "#filterChips",
    onChange: reloadTable,
  });

  picker
    .load()
    .always(function () {
      initPage();
      AdminTable.openFromUrl(page && page.table, openCommentDetails);
    })
    .fail(function () {
      toastr.error("خطا در دریافت فیلدهای فیلتر.", "خطا");
    });
});
//#endregion
