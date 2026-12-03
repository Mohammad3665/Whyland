/* ============================================================
   Shared Select2 ("whyland" theme) helper for public listing pages.
   Enhances all [data-select2-sort] controls automatically and
   exposes window.WhylandSelect2.dress for dynamic sidebar controls.
   ============================================================ */
(function (window) {
  "use strict";

  var $ = window.jQuery;
  var hasSelect2 = !!($ && $.fn && typeof $.fn.select2 === "function");

  var persianLanguage = {
    noResults: function () {
      return "نتیجه‌ای یافت نشد";
    },
    searching: function () {
      return "در حال جستجو...";
    },
  };

  function dress(element, options) {
    if (!hasSelect2 || !element) {
      return;
    }

    var $el = $(element);
    if ($el.data("select2")) {
      $el.select2("destroy");
    }

    $el.select2(
      $.extend(
        {
          theme: "whyland",
          dir: "rtl",
          width: "100%",
          minimumResultsForSearch: 6,
          language: persianLanguage,
        },
        options || {},
      ),
    );
  }

  function initSortSelects() {
    var sortSelects = document.querySelectorAll("[data-select2-sort]");
    sortSelects.forEach(function (select) {
      if (select.dataset.whylandSortBound === "true") {
        return;
      }
      select.dataset.whylandSortBound = "true";

      dress(select, {
        minimumResultsForSearch: Infinity,
        selectionCssClass: "whyland-select2-selection--pill",
      });

      if (hasSelect2) {
        $(select).on("change", function () {
          if (this.form) this.form.submit();
        });
      } else {
        select.addEventListener("change", function () {
          if (this.form) this.form.submit();
        });
      }
    });
  }

  window.WhylandSelect2 = {
    hasSelect2: hasSelect2,
    persianLanguage: persianLanguage,
    dress: dress,
    initSortSelects: initSortSelects,
  };

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", initSortSelects);
  } else {
    initSortSelects();
  }
})(window);
