//#region Episode Attachment Trash Page
(function ($) {
  "use strict";

  function episodeId() {
    return parseInt($("#episodeId").val(), 10) || 0;
  }

  function sizeText(row) {
    var bytes = Number(row.size || 0);
    if (bytes >= 1024 * 1024) return (bytes / (1024 * 1024)).toFixed(1) + " مگابایت";
    if (bytes >= 1024) return (bytes / 1024).toFixed(1) + " کیلوبایت";
    return bytes.toLocaleString("fa-IR") + " بایت";
  }

  $(function () {
    AdminTrashTable.init({
      tableId: "kt_attachment_trash_table",
      rowsUrl: "?handler=Rows&episodeId=" + episodeId(),
      fieldsUrl: "?handler=Fields",
      labels: {
        restoredMessage: "پیوست با موفقیت بازگردانی شد.",
        purgedMessage: "پیوست برای همیشه حذف شد.",
        loadFailed: "خطا در دریافت سطل اشغال پیوست‌ها.",
      },
      columns: [
        {
          render: function (row) {
            return $('<span class="text-gray-800 fw-bold">').text(row.fileName);
          },
        },
        { render: function (row) { return $('<span class="text-gray-600">').text(row.contentType); } },
        { render: function (row) { return $('<span class="text-gray-600">').text(sizeText(row)); } },
        {
          render: function (row) {
            return $('<span class="text-gray-600">').text(AdminTable.faDateTime(row.deletedAt));
          },
        },
      ],
      detailsTitle: function (row) {
        return row.fileName;
      },
      detailsFields: [
        { label: "نام فایل", value: function (row) { return row.fileName; } },
        { label: "نوع فایل", value: function (row) { return row.contentType; } },
        { label: "حجم", value: sizeText },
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
