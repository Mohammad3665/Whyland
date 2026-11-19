//#region Course Trash Page
/**
 * «سطل اشغال دوره‌ها»: the live course columns with «تاریخ ایجاد» replaced by «تاریخ حذف» and the
 * trash actions. Everything generic (filter picker, details modal, restore/purge) is in
 * admin-trash-table.js; only the cells are declared here.
 */
(function ($) {
  "use strict";

  function statusBadge(row) {
    var text = row.displayStatus === 1 ? "منتشرشده" : row.displayStatus === 2 ? "پنهان" : "پیش‌نویس";
    var modifier = row.displayStatus === 1 ? "success" : row.displayStatus === 2 ? "warning" : "secondary";
    return $('<span class="badge badge-light-' + modifier + '">').text(text);
  }

  function statusText(row) {
    return row.displayStatus === 1 ? "منتشرشده" : row.displayStatus === 2 ? "پنهان" : "پیش‌نویس";
  }

  function priceText(row) {
    return row.price === null || row.price === undefined
      ? "رایگان"
      : Number(row.price).toLocaleString("fa-IR") + " تومان";
  }

  $(function () {
    AdminTrashTable.init({
      tableId: "kt_course_trash_table",
      rowsUrl: "?handler=Rows",
      fieldsUrl: "?handler=Fields",
      labels: {
        restoredMessage: "دوره با موفقیت بازگردانی شد.",
        purgedMessage: "دوره برای همیشه حذف شد.",
        loadFailed: "خطا در دریافت لیست سطل اشغال دوره‌ها.",
      },
      columns: [
        {
          render: function (row) {
            if (!row.mainImageUrl) return { text: "—" };
            return $('<img class="rounded" style="width:48px;height:36px;object-fit:cover">')
              .attr("src", row.mainImageUrl);
          },
        },
        {
          render: function (row) {
            return $('<span class="text-gray-800 fw-bold">').text(row.name);
          },
        },
        {
          render: function (row) {
            return row.categoryNames
              ? $('<span class="text-gray-600">').text(row.categoryNames)
              : $('<span class="text-muted">').text("—");
          },
        },
        {
          render: function (row) {
            return row.instructorNames
              ? $('<span class="text-gray-600">').text(row.instructorNames)
              : $('<span class="text-muted">').text("—");
          },
        },
        { render: function (row) { return $('<span class="text-gray-800">').text(priceText(row)); } },
        { render: statusBadge, align: "center" },
        {
          render: function (row) {
            return $('<span class="text-gray-600">').text(AdminTable.faDateTime(row.deletedAt));
          },
        },
      ],
      detailsTitle: function (row) {
        return row.name;
      },
      detailsFields: [
        { label: "نام دوره", value: function (row) { return row.name; } },
        { label: "نام لاتین", value: function (row) { return row.latinName; } },
        { label: "اسلاگ", value: function (row) { return row.slug; } },
        { label: "دسته‌بندی‌ها", value: function (row) { return row.categoryNames; } },
        { label: "مدرس‌ها", value: function (row) { return row.instructorNames; } },
        { label: "قیمت", value: priceText },
        { label: "وضعیت نمایش", value: statusText },
        { label: "فروش فعال", value: function (row) { return row.isSaleActive ? "بله" : "خیر"; } },
        { label: "ویژه", value: function (row) { return row.isFeatured ? "بله" : "خیر"; } },
        { label: "شگفت‌انگیز", value: function (row) { return row.isAmazing ? "بله" : "خیر"; } },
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
