//#region Course FAQ Trash Page
(function ($) {
  "use strict";

  function courseId() {
    return parseInt($("#courseId").val(), 10) || 0;
  }

  function statusBadge(row) {
    return $('<span class="badge badge-light-' + (row.isActive ? "success" : "danger") + '">').text(
      row.isActive ? "فعال" : "غیرفعال",
    );
  }

  $(function () {
    AdminTrashTable.init({
      tableId: "kt_course_faq_trash_table",
      rowsUrl: "?handler=Rows&courseId=" + courseId(),
      fieldsUrl: "?handler=Fields",
      labels: {
        restoredMessage: "سوال با موفقیت بازگردانی شد.",
        purgedMessage: "سوال برای همیشه حذف شد.",
        loadFailed: "خطا در دریافت سطل اشغال سوالات.",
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
        { render: statusBadge, align: "center" },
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
        { label: "عنوان سوال", value: function (row) { return row.title; } },
        { label: "متن پاسخ", value: function (row) { return row.description; } },
        { label: "ترتیب نمایش", value: function (row) { return row.displayOrder; } },
        { label: "وضعیت", value: function (row) { return row.isActive ? "فعال" : "غیرفعال"; } },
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
