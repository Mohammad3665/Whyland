(function ($) {
  "use strict";

  var PRIORITY_MAP = {
    1: { label: "کم", badge: "info", enumName: "Low" },
    2: { label: "عادی", badge: "primary", enumName: "Normal" },
    3: { label: "فوری", badge: "danger", enumName: "High" },
  };

  function deptId() {
    return parseInt($("#currentDepartmentId").val(), 10) || 0;
  }

  $(function () {
    AdminTrashTable.init({
      tableId: "kt_support_topic_trash_table",
      rowsUrl: "?handler=Rows&departmentId=" + deptId(),
      fieldsUrl: "?handler=Fields&departmentId=" + deptId(),
      mapEntity: function (row) {
        var p = PRIORITY_MAP[row.priority];
        return $.extend({}, row, {
          priority: p ? p.enumName : String(row.priority),
        });
      },
      labels: {
        restoredMessage: "موضوع با موفقیت بازگردانی شد.",
        purgedMessage: "موضوع برای همیشه حذف شد.",
        loadFailed: "خطا در دریافت سطل آشغال موضوعات.",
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
            return $('<span class="text-gray-800 fw-bold">').text(row.title);
          },
        },
        {
          render: function (row) {
            var p = PRIORITY_MAP[row.priority];
            if (!p) return $('<span class="text-muted">').text("—");
            return $('<span class="badge badge-light-' + p.badge + '">').text(p.label);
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
        return row.title;
      },
      detailsFields: [
        { label: "عنوان موضوع", value: function (row) { return row.title; } },
        { label: "دپارتمان", value: function (row) { return row.departmentName; } },
        {
          label: "اولویت پیش‌فرض",
          value: function (row) {
            var p = PRIORITY_MAP[row.priority];
            return p ? p.label : "—";
          },
        },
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
