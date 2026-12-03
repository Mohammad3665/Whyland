//#region Scoped Comments Trash Page
(function ($) {
  "use strict";

  $(function () {
    var $table = $("#kt_comments_trash_table");
    var scopeParam = $table.attr("data-scope-param") || "courseId";
    var scopeId = $table.attr("data-scope-id") || "";
    var targetLabel = $table.attr("data-target-type") || "هدف";
    var scopeSuffix = "&" + encodeURIComponent(scopeParam) + "=" + encodeURIComponent(scopeId);

    AdminTrashTable.init({
      tableId: "kt_comments_trash_table",
      rowsUrl: "?handler=Rows" + scopeSuffix,
      fieldsUrl: "?handler=Fields",
      restoreHandler: "Restore" + scopeSuffix,
      purgeHandler: "Purge" + scopeSuffix,
      labels: {
        restoredMessage: "دیدگاه با موفقیت بازگردانی شد.",
        purgedMessage: "دیدگاه برای همیشه حذف شد.",
        loadFailed: "خطا در دریافت سطل اشغال دیدگاه‌ها.",
      },
      columns: [
        {
          render: function (row) {
            return row.parentId
              ? AdminTable.badge("info", "پاسخ به #" + AdminTable.faDigits(row.parentId))
              : AdminTable.badge("primary", "دیدگاه اصلی");
          },
          align: "center",
        },
        {
          render: function (row) {
            var firstLine = (row.body || "").replace(/\s+/g, " ").trim();
            return $('<span class="comment-clamp text-gray-700">')
              .text(firstLine || "—")
              .attr("title", row.body || "");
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
              row.createdAt ? AdminTable.faDate(row.createdAt) : "—",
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
        return "دیدگاه #" + AdminTable.faDigits(row.id);
      },
      detailsFields: [
        { label: "شناسه دیدگاه", value: function (row) { return AdminTable.faDigits(row.id); } },
        {
          label: targetLabel,
          value: function (row) {
            return row.courseName || row.blogPostTitle || "—";
          },
        },
        {
          label: "نوع",
          value: function (row) {
            return row.parentId ? "پاسخ به #" + AdminTable.faDigits(row.parentId) : "دیدگاه اصلی";
          },
        },
        { label: "نویسنده", value: function (row) { return row.authorName || "—"; } },
        { label: "متن دیدگاه", value: function (row) { return row.body || "—"; } },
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
