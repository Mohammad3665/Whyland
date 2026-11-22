/* ============================================================
   Public course filter picker
   The field list the server rendered says which operators each
   field accepts and, for a closed field, which values it offers.
   This script only fills those two controls from that list; the
   condition itself is applied by the server on submit.
   ============================================================ */
(function () {
  "use strict";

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
    valueWrap.innerHTML = "";

    if (field && field.options && field.options.length > 0) {
      var select = document.createElement("select");
      select.name = "newValue";
      select.id = "filter-value";
      select.className =
        "w-full cursor-pointer rounded-lg border border-border bg-white px-3 py-2 text-xs text-dark focus:border-primary focus:outline-none";

      field.options.forEach(function (option) {
        var item = document.createElement("option");
        item.value = option.value;
        item.textContent = option.label;
        select.appendChild(item);
      });

      valueWrap.appendChild(select);
      return;
    }

    var input = document.createElement("input");
    input.type = field && field.kind === "number" ? "number" : "text";
    input.name = "newValue";
    input.id = "filter-value";
    input.className =
      "w-full rounded-lg border border-border bg-white px-3 py-2 text-xs text-dark focus:border-primary focus:outline-none";
    valueWrap.appendChild(input);
  }

  function renderOperators(field) {
    operatorSelect.innerHTML = "";

    if (!field) {
      return;
    }

    field.operators.forEach(function (name) {
      var option = document.createElement("option");
      option.value = name;
      option.textContent = operatorLabels[name] || name;
      operatorSelect.appendChild(option);
    });
  }

  function render() {
    var field = currentField();
    renderOperators(field);
    renderValue(field);
  }

  fieldSelect.addEventListener("change", render);
  render();
})();
