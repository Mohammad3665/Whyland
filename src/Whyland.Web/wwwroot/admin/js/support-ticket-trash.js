(function ($) {
  "use strict";

  var STATUS_MAP = {
    1: { label: "جدید (منتظر پاسخ)", badge: "warning", enumName: "Open" },
    2: { label: "پاسخ داده‌شده", badge: "success", enumName: "Answered" },
    3: { label: "پاسخ کاربر", badge: "danger", enumName: "CustomerReplied" },
    4: { label: "بسته شده", badge: "secondary", enumName: "Closed" },
  };

  $(function () {
    AdminTrashTable.init({
      tableId: "kt_support_ticket_trash_table",
      rowsUrl: "?handler=Rows",
      fieldsUrl: "?handler=Fields",
      displayName: function (row) {
        return "#" + row.number + " — " + row.subject;
      },
      mapEntity: function (row) {
        var st = STATUS_MAP[row.status];
        return $.extend({}, row, {
          status: st ? st.enumName : String(row.status),
        });
      },
      labels: {
        restoredMessage: "تیکت با موفقیت بازگردانی شد.",
        purgedMessage: "تیکت برای همیشه حذف شد.",
        loadFailed: "خطا در دریافت سطل آشغال تیکت‌ها.",
      },
      columns: [
        {
          render: function (row) {
            return $('<span class="fw-bold text-gray-900" dir="ltr">').text("#" + row.number);
          },
        },
        {
          render: function (row) {
            return $('<span class="fw-bold text-gray-900 d-block text-truncate" style="max-width:260px;">')
              .attr("title", row.subject)
              .text(row.subject);
          },
        },
        {
          render: function (row) {
            return $('<span class="text-gray-800 fw-semibold">').text(row.customerName || "—");
          },
        },
        {
          render: function (row) {
            return $('<span class="text-gray-700">').text(row.departmentName || "—");
          },
        },
        {
          render: function (row) {
            var st = STATUS_MAP[row.status];
            if (!st) return $('<span class="text-muted">').text("—");
            return $('<span class="badge badge-light-' + st.badge + '">').text(st.label);
          },
          align: "center",
        },
        {
          render: function (row) {
            return $('<span class="text-gray-600">').text(AdminTrashTable.faDateTime(row.deletedAt));
          },
        },
      ],
      detailsTitle: function (row) {
        return "تیکت #" + row.number + " — " + row.subject;
      },
      detailsFields: [
        { label: "شماره تیکت", value: function (row) { return "#" + row.number; } },
        { label: "عنوان تیکت", value: function (row) { return row.subject; } },
        { label: "نام کاربر", value: function (row) { return row.customerName; } },
        { label: "نام دپارتمان", value: function (row) { return row.departmentName; } },
        { label: "عنوان موضوع", value: function (row) { return row.topicTitle; } },
        {
          label: "وضعیت",
          value: function (row) {
            var st = STATUS_MAP[row.status];
            return st ? st.label : "—";
          },
        },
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
