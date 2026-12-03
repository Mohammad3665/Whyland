/* ============================================================
   Public course listing sidebar advanced filter picker.
   The field list the server rendered says which operators each
   field accepts and, for a closed field, which values it offers.
   This script enhances the sidebar selects using window.WhylandSelect2
   and rebuilds dependent controls when the chosen field changes.
   ============================================================ */
(function () {
  "use strict";

  var $ = window.jQuery;
  var select2Helper = window.WhylandSelect2;
  var hasSelect2 = !!(select2Helper && select2Helper.hasSelect2);

  function dressSelect(element, options) {
    if (select2Helper && typeof select2Helper.dress === "function") {
      select2Helper.dress(element, options);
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
      select.setAttribute("aria-labelledby", "filter-value-label");
      select.className =
        "h-10 w-full cursor-pointer rounded-lg border border-border bg-white px-3 text-xs text-dark focus:border-primary focus:outline-none";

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
    input.setAttribute("aria-labelledby", "filter-value-label");
    input.className =
      "h-10 w-full rounded-lg border border-border bg-white px-3 text-xs text-dark focus:border-primary focus:outline-none";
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

  function bindSelectLabel(labelId, getControl) {
    var label = document.getElementById(labelId);
    if (!label) return;

    label.addEventListener("click", function (event) {
      event.preventDefault();
      event.stopPropagation();

      var control = getControl();
      if (!control) return;

      if (hasSelect2 && $(control).data("select2")) {
        $(control).select2("open");
      } else {
        control.focus();
      }
    });
  }

  bindSelectLabel("filter-field-label", function () {
    return fieldSelect;
  });
  bindSelectLabel("filter-operator-label", function () {
    return operatorSelect;
  });
  bindSelectLabel("filter-value-label", function () {
    return document.getElementById("filter-value");
  });

  if (hasSelect2) {
    $(fieldSelect).on("change", render);
  } else {
    fieldSelect.addEventListener("change", render);
  }

  render();
})();
