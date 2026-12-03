//#region Coupon Trash Page
(function ($) {
  "use strict";

  var COUPON_TYPE_LABELS = {
    0: "درصدی",
    1: "مبلغ ثابت",
  };

  function faCouponDate(value) {
    if (!value) return "—";
    var parts = String(value).slice(0, 10).split("-");
    if (parts.length !== 3) return "—";
    return new Date(Number(parts[0]), Number(parts[1]) - 1, Number(parts[2])).toLocaleDateString("fa-IR");
  }

  function formatValue(row) {
    if (row.type === 0) return Number(row.value || 0).toLocaleString("fa-IR") + "%";
    return Number(row.value || 0).toLocaleString("en-US") + " تومان";
  }

  function formatMoney(amount) {
    if (amount === null || amount === undefined) return "—";
    return Number(amount).toLocaleString("en-US") + " تومان";
  }

  var couponTrashKinds = {
    couponType: {
      fill: function ($select) {
        $select.append($("<option>").val("").text("انتخاب نوع..."));
        $select.append($("<option>").val("0").text(COUPON_TYPE_LABELS[0]));
        $select.append($("<option>").val("1").text(COUPON_TYPE_LABELS[1]));
      },
      label: function (_field, value) {
        return String(value)
          .split(",")
          .map(function (part) {
            return COUPON_TYPE_LABELS[part] || part;
          })
          .join("، ");
      },
    },
  };

  $(function () {
    AdminTrashTable.init({
      tableId: "kt_coupon_trash_table",
      rowsUrl: "?handler=Rows",
      fieldsUrl: "?handler=Fields",
      kinds: couponTrashKinds,
      labels: {
        restoredMessage: "کد تخفیف با موفقیت بازگردانی شد.",
        purgedMessage: "کد تخفیف برای همیشه حذف شد.",
        loadFailed: "خطا در دریافت سطل اشغال کدهای تخفیف.",
      },
      columns: [
        {
          render: function (row) {
            return $('<span class="text-gray-800 fw-bold" dir="ltr">').text(row.code);
          },
        },
        {
          render: function (row) {
            return $('<span class="badge badge-light-info">').text(COUPON_TYPE_LABELS[row.type] || "—");
          },
        },
        {
          render: function (row) {
            return $('<span class="text-gray-800 fw-bold" dir="ltr">').text(
              row.type === 0 ? row.value + "%" : Number(row.value || 0).toLocaleString("en-US"),
            );
          },
        },
        {
          render: function (row) {
            var $wrap = $('<span class="nowrap-cell">');
            $wrap.append($('<span class="text-gray-800 fw-bold">').text(row.usedCount));
            $wrap.append(
              $('<span class="text-muted fs-8">').text(row.usageLimit ? " / " + row.usageLimit : " / نامحدود"),
            );
            return $wrap;
          },
        },
        {
          align: "center",
          render: function (row) {
            var count = Number(row.orderCount || 0);
            return count > 0
              ? $('<span class="badge badge-light-warning">').text(count.toLocaleString("fa-IR"))
              : $('<span class="badge badge-light-secondary">').text("۰");
          },
        },
        {
          render: function (row) {
            return $('<span class="text-gray-600 fs-7 nowrap-cell">').text(AdminTable.faDateTime(row.deletedAt));
          },
        },
      ],
      detailsTitle: function (row) {
        return row.code;
      },
      detailsFields: [
        { label: "کد تخفیف", value: function (row) { return row.code; } },
        { label: "نوع", value: function (row) { return COUPON_TYPE_LABELS[row.type] || "—"; } },
        { label: "مقدار", value: formatValue },
        { label: "حداقل مبلغ سفارش", value: function (row) { return formatMoney(row.minOrderAmount); } },
        {
          label: "میزان استفاده",
          value: function (row) {
            return row.usedCount + (row.usageLimit ? " از " + row.usageLimit : " (نامحدود)");
          },
        },
        {
          label: "سفارش‌های مرتبط",
          value: function (row) {
            return Number(row.orderCount || 0).toLocaleString("fa-IR");
          },
        },
        { label: "تاریخ شروع", value: function (row) { return faCouponDate(row.startDate); } },
        { label: "تاریخ پایان", value: function (row) { return faCouponDate(row.endDate); } },
        { label: "وضعیت پیش از حذف", value: function (row) { return row.isActive ? "فعال" : "غیرفعال"; } },
        { label: "تاریخ ایجاد", value: function (row) { return AdminTable.faDateTime(row.createdAt); } },
        { label: "کاربر ایجادکننده", value: function (row) { return row.createdByName; } },
      ],
    });
  });
})(jQuery);
//#endregion
