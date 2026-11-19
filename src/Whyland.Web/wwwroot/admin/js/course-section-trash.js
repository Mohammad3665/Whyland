//#region Course Section Trash Page
(function ($) {
  "use strict";

  function courseId() {
    return parseInt($("#courseId").val(), 10) || 0;
  }

  $(function () {
    AdminTrashTable.init({
      tableId: "kt_course_section_trash_table",
      rowsUrl: "?handler=Rows&courseId=" + courseId(),
      fieldsUrl: "?handler=Fields",
      labels: {
        restoredMessage: "سرفصل با موفقیت بازگردانی شد.",
        purgedMessage: "سرفصل برای همیشه حذف شد.",
        loadFailed: "خطا در دریافت سطل اشغال سرفصل‌ها.",
      },
      columns: [
        {
          render: function (row) {
            return $('<span class="badge badge-light-secondary">').text(
              Number(row.displayOrder || 0).toLocaleString("fa-IR"),
            );
          },
          align: "center",
        },
        {
          render: function (row) {
            return $('<span class="text-gray-800 fw-bold">').text(row.title);
          },
        },
        {
          render: function (row) {
            return $('<span class="badge badge-light-primary">').text(
              Number(row.episodeCount || 0).toLocaleString("fa-IR") + " اپیزود",
            );
          },
        },
        {
          render: function (row) {
            return $('<span class="text-gray-600">').text(AdminTable.faDateTime(row.deletedAt));
          },
        },
      ],
      detailsTitle: function (row) {
        return row.title;
      },
      detailsFields: [
        { label: "عنوان سرفصل", value: function (row) { return row.title; } },
        { label: "ترتیب نمایش", value: function (row) { return row.displayOrder; } },
        { label: "تعداد اپیزودها", value: function (row) { return row.episodeCount; } },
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
