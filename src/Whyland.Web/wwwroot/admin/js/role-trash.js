//#region Role Trash Page
(function ($) {
  "use strict";

  $(function () {
    AdminTrashTable.init({
      tableId: "kt_role_trash_table",
      rowsUrl: "?handler=Rows",
      fieldsUrl: "?handler=Fields",
      labels: {
        restoredMessage: "نقش با موفقیت بازگردانی شد.",
        purgedMessage: "نقش برای همیشه حذف شد.",
        loadFailed: "خطا در دریافت سطل اشغال نقش‌ها.",
      },
      columns: [
        {
          render: function (row) {
            return $('<span class="text-gray-800 fw-bold">').text(row.title);
          },
        },
        { render: function (row) { return $('<span class="text-gray-600">').text(row.name); } },
        {
          render: function (row) {
            return row.isSystem
              ? $('<span class="badge badge-light-warning">').text("سیستمی")
              : $('<span class="badge badge-light-secondary">').text("سفارشی");
          },
        },
        {
          render: function (row) {
            return $('<span class="badge badge-light-info">').text(
              Number(row.userCount || 0).toLocaleString("fa-IR"),
            );
          },
        },
        {
          render: function (row) {
            return $('<span class="badge badge-light-primary">').text(
              Number(row.permissionCount || 0).toLocaleString("fa-IR"),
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
        { label: "عنوان", value: function (row) { return row.title; } },
        { label: "نام (Name)", value: function (row) { return row.name; } },
        { label: "نوع", value: function (row) { return row.isSystem ? "سیستمی" : "سفارشی"; } },
        { label: "تعداد کاربران", value: function (row) { return row.userCount; } },
        { label: "دسترسی‌ها", value: function (row) { return row.permissionCount; } },
        {
          label: "تاریخ ایجاد",
          value: function (row) {
            return AdminTable.faDateTime(row.createdAt);
          },
        },
        { label: "کاربر ایجادکننده", value: function (row) { return row.createdByName; } },
      ],
    });
  });
})(jQuery);
//#endregion
