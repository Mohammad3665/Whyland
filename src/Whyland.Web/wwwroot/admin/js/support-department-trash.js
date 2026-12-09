(function ($) {
  "use strict";

  $(function () {
    AdminTrashTable.init({
      tableId: "kt_support_department_trash_table",
      rowsUrl: "?handler=Rows",
      fieldsUrl: "?handler=Fields",
      labels: {
        restoredMessage: "دپارتمان با موفقیت بازگردانی شد.",
        purgedMessage: "دپارتمان برای همیشه حذف شد.",
        loadFailed: "خطا در دریافت سطل آشغال دپارتمان‌ها.",
      },
      columns: [
        {
          render: function (row) {
            return $('<span class="badge badge-light-secondary">').text(
              Number(row.displayOrder || 0).toLocaleString("fa-IR")
            );
          },
          align: "center",
        },
        {
          render: function (row) {
            return $('<span class="text-gray-800 fw-bold">').text(row.name);
          },
        },
        {
          render: function (row) {
            return $('<span class="dept-desc-clamp text-gray-600 fs-7">')
              .attr("title", row.description || "")
              .text(row.description || "—");
          },
        },
        {
          render: function (row) {
            return $('<span class="text-gray-600">').text(AdminTrashTable.faDateTime(row.deletedAt));
          },
        },
      ],
      detailsTitle: function (row) {
        return row.name;
      },
      detailsFields: [
        { label: "نام دپارتمان", value: function (row) { return row.name; } },
        { label: "توضیحات راهنما", value: function (row) { return row.description || "—"; } },
        { label: "ترتیب نمایش", value: function (row) { return row.displayOrder; } },
        {
          label: "تاریخ ایجاد",
          value: function (row) {
            return AdminTrashTable.faDateTime(row.createdAt);
          },
        },
      ],
    });
  });
})(jQuery);
