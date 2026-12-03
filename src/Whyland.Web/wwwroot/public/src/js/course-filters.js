/* ============================================================
   Public course listing filters (Sort Select2 + sidebar picker)
   The field list the server rendered says which operators each
   field accepts and, for a closed field, which values it offers.
   This script enhances the sort box and the sidebar controls with
   Select2 (synced with the public theme) and rebuilds dependent
   controls when the chosen field changes.
   ============================================================ */
(function () {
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

  function dressSelect(element, options) {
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

  // Top bar sort control: Select2 pill synced with the search input height.
  var sortSelect = document.getElementById("course-sort-select");
  if (sortSelect) {
    dressSelect(sortSelect, {
      minimumResultsForSearch: Infinity,
      selectionCssClass: "whyland-select2-selection--pill",
    });

    if (hasSelect2) {
      $(sortSelect).on("change", function () {
        if (this.form) this.form.submit();
      });
    } else {
      sortSelect.addEventListener("change", function () {
        if (this.form) this.form.submit();
      });
    }
  }

  var source = document.getElementById("course-filter-fields");
  var fieldSelect = document.getElementById("filter-field");
  var operatorSelect = document.getElementById("filter-operator");
  var valueWrap = document.getElementById("filter-value-wrap");

  if (!source || !fieldSelect || !operatorSelect || !valueWrap) {
    return;
  }

  var fields = [];

  try {
    fields = JSON.parse(source.textContent || "[]");
  } catch (error) {
    return;
  }

  var operatorLabels = {
    Equals: "برابر",
    NotEquals: "نابرابر",
    Contains: "شامل",
    StartsWith: "شروع با",
    EndsWith: "پایان با",
    GreaterThan: "بزرگ‌تر از",
    GreaterThanOrEqual: "بزرگ‌تر یا مساوی",
    LessThan: "کوچک‌تر از",
    LessThanOrEqual: "کوچک‌تر یا مساوی",
    In: "یکی از",
  };

  function currentField() {
    var name = fieldSelect.value;

    for (var index = 0; index < fields.length; index += 1) {
      if (fields[index].property === name) {
        return fields[index];
      }
    }

    return null;
  }

  function renderValue(field) {
    if (hasSelect2) {
      $(valueWrap)
        .find("select")
        .each(function () {
          if ($(this).data("select2")) {
            $(this).select2("destroy");
          }
        });
    }

    valueWrap.innerHTML = "";

    if (field && field.options && field.options.length > 0) {
      var select = document.createElement("select");
      select.name = "newValue";
      select.id = "filter-value";
      select.className =
        "h-[38px] w-full cursor-pointer rounded-lg border border-border bg-white px-3 text-xs text-dark focus:border-primary focus:outline-none";

      field.options.forEach(function (option) {
        var item = document.createElement("option");
        item.value = option.value;
        item.textContent = option.label;
        select.appendChild(item);
      });

      valueWrap.appendChild(select);
      dressSelect(select, {
        dropdownCssClass: "whyland-select2-dropdown--sidebar",
      });
      return;
    }

    var input = document.createElement("input");
    input.type = field && field.kind === "number" ? "number" : "text";
    input.name = "newValue";
    input.id = "filter-value";
    input.className =
      "h-[38px] w-full rounded-lg border border-border bg-white px-3 text-xs text-dark focus:border-primary focus:outline-none";
    valueWrap.appendChild(input);
  }

  function renderOperators(field) {
    operatorSelect.innerHTML = "";

    if (!field) {
      if (hasSelect2 && $(operatorSelect).data("select2")) {
        $(operatorSelect).trigger("change.select2");
      }
      return;
    }

    field.operators.forEach(function (name) {
      var option = document.createElement("option");
      option.value = name;
      option.textContent = operatorLabels[name] || name;
      operatorSelect.appendChild(option);
    });

    if (hasSelect2 && $(operatorSelect).data("select2")) {
      $(operatorSelect).trigger("change.select2");
    }
  }

  function render() {
    var field = currentField();
    renderOperators(field);
    renderValue(field);
  }

  dressSelect(fieldSelect, {
    dropdownCssClass: "whyland-select2-dropdown--sidebar",
  });
  dressSelect(operatorSelect, {
    minimumResultsForSearch: Infinity,
    dropdownCssClass: "whyland-select2-dropdown--sidebar",
  });

  if (hasSelect2) {
    $(fieldSelect).on("change", render);
  } else {
    fieldSelect.addEventListener("change", render);
  }

  render();
})();
