//#region Comments Trash Page
(function ($) {
  "use strict";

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

  /** The public URL of the page a comment belongs to. */
  function commentTargetUrl(comment) {
    if (comment.courseSlug) return "/courses/" + encodeURIComponent(comment.courseSlug);
    if (comment.blogPostSlug) return "/blog/" + encodeURIComponent(comment.blogPostSlug);
    return null;
  }

  $(function () {
    AdminTrashTable.init({
      tableId: "kt_comments_trash_table",
      rowsUrl: "?handler=Rows",
      fieldsUrl: "?handler=Fields",
      kinds: commentFilterKinds,
      labels: {
        restoredMessage: "دیدگاه با موفقیت بازگردانی شد.",
        purgedMessage: "دیدگاه برای همیشه حذف شد.",
        loadFailed: "خطا در دریافت سطل اشغال دیدگاه‌ها.",
      },
      columns: [
        {
          render: function (row) {
            var isCourse = row.courseId !== null && row.courseId !== undefined;
            return $(
              '<span class="badge badge-light-' + (isCourse ? "primary" : "info") + '">',
            ).text(isCourse ? "دوره" : "مقاله");
          },
          align: "center",
        },
        {
          render: function (row) {
            var isCourse = row.courseId !== null && row.courseId !== undefined;
            var targetLabel = isCourse ? row.courseName : row.blogPostTitle;
            var targetUrl = commentTargetUrl(row);
            var $target = $('<span class="comment-target-clamp">')
              .text(targetLabel || "—")
              .attr("title", targetLabel || "");

            return targetUrl
              ? $("<a>")
                  .attr("href", targetUrl)
                  .attr("target", "_blank")
                  .attr("rel", "noopener")
                  .addClass("text-gray-800 fw-bold text-hover-primary")
                  .append($target)
              : $target;
          },
        },
        {
          render: function (row) {
            var firstLine = (row.body || "").replace(/\s+/g, " ").trim();
            return $('<span class="comment-clamp text-gray-700">')
              .text(firstLine)
              .attr("title", firstLine);
          },
        },
        {
          render: function (row) {
            return $('<span class="comment-clamp text-gray-800">')
              .text(row.authorName || "—")
              .attr("title", row.authorName || "");
          },
        },
        {
          render: function (row) {
            return $('<span class="text-gray-600">').text(
              row.createdAt ? new Date(row.createdAt).toLocaleDateString("fa-IR") : "—",
            );
          },
          align: "center",
        },
        {
          render: function (row) {
            return $('<span class="text-gray-600">').text(
              row.deletedAt ? AdminTable.faDateTime(row.deletedAt) : "—",
            );
          },
          align: "center",
        },
      ],
      detailsTitle: function (row) {
        return "دیدگاه #" + row.id;
      },
      detailsFields: [
        { label: "شناسه دیدگاه", value: function (row) { return row.id; } },
        {
          label: "نوع",
          value: function (row) {
            return (row.courseId !== null && row.courseId !== undefined) ? "دوره" : "مقاله";
          },
        },
        {
          label: "دوره / مقاله",
          value: function (row) {
            return (row.courseId !== null && row.courseId !== undefined) ? (row.courseName || "—") : (row.blogPostTitle || "—");
          },
        },
        { label: "نویسنده", value: function (row) { return row.authorName || "—"; } },
        { label: "متن دیدگاه", value: function (row) { return row.body; } },
        {
          label: "تاریخ ایجاد",
          value: function (row) {
            return AdminTable.faDateTime(row.createdAt);
          },
        },
      ],
    });
  });
})(jQuery);
//#endregion
