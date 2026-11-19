//#region Episode Trash Page
(function ($) {
  "use strict";

  function sectionId() {
    return parseInt($("#sectionId").val(), 10) || 0;
  }

  function formatDuration(totalSeconds) {
    var seconds = Number(totalSeconds || 0);
    if (!seconds) return "—";
    var hours = Math.floor(seconds / 3600);
    var minutes = Math.floor((seconds % 3600) / 60);
    var rest = seconds % 60;
    var parts = [];
    if (hours) parts.push(hours + " ساعت");
    if (minutes) parts.push(minutes + " دقیقه");
    if (!hours && rest) parts.push(rest + " ثانیه");
    return parts.join(" و ") || "—";
  }

  function videoText(row) {
    if (!row.hasVideo) return "بدون ویدیو";
    return "دارد";
  }

  $(function () {
    AdminTrashTable.init({
      tableId: "kt_episode_trash_table",
      rowsUrl: "?handler=Rows&sectionId=" + sectionId(),
      fieldsUrl: "?handler=Fields",
      labels: {
        restoredMessage: "اپیزود با موفقیت بازگردانی شد.",
        purgedMessage: "اپیزود برای همیشه حذف شد.",
        loadFailed: "خطا در دریافت سطل اشغال اپیزودها.",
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
        { render: function (row) { return $('<span class="text-gray-600">').text(formatDuration(row.durationSeconds)); } },
        { render: function (row) { return $('<span class="text-gray-600">').text(videoText(row)); } },
        {
          render: function (row) {
            return $('<span class="badge badge-light-info">').text(
              Number(row.attachmentCount || 0).toLocaleString("fa-IR") + " پیوست",
            );
          },
        },
        {
          render: function (row) {
            return row.isFree
              ? $('<span class="badge badge-light-success">').text("رایگان")
              : $('<span class="badge badge-light-secondary">').text("نیازمند خرید");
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
        { label: "عنوان اپیزود", value: function (row) { return row.title; } },
        { label: "توضیحات", value: function (row) { return row.description; } },
        { label: "ترتیب نمایش", value: function (row) { return row.displayOrder; } },
        { label: "مدت زمان", value: function (row) { return formatDuration(row.durationSeconds); } },
        { label: "ویدیو", value: videoText },
        { label: "لینک ویدیو", value: function (row) { return row.videoUrl; } },
        { label: "تعداد پیوست", value: function (row) { return row.attachmentCount; } },
        { label: "رایگان", value: function (row) { return row.isFree ? "بله" : "خیر"; } },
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
