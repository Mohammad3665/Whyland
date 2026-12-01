/* =========================================================
 * jalali-datepicker.js — the panel's Jalali (Persian) date picker
 *
 * The admin never sees the Gregorian date: the field shows «۱۴۰۵/۰۹/۱۰» while the server keeps
 * receiving the same `yyyy-MM-dd` value every handler already expects. The Gregorian form lives on
 * `input._jalali.getIso()`, so a page (or admin-table.js) reads it without converting anything.
 *
 * It replaces the Gregorian calendar the theme ships: no dependency beyond jQuery-free DOM and the
 * site's own Bootstrap/Metronic styles. The conversion is the Borkowski algorithm the public
 * site's picker already uses, so both sides of the project agree on every day.
 *
 * Usage:
 *   JalaliDatePicker.attach(inputEl);          // one field, opens on click
 *   JalaliDatePicker.setValue(inputEl, "2026-12-01");
 *   JalaliDatePicker.getValue(inputEl);        // "2026-12-01" or ""
 * ========================================================= */
(function (window, document) {
  "use strict";

  //#region Constants
  var J_MONTHS = [
    "فروردین", "اردیبهشت", "خرداد", "تیر", "مرداد", "شهریور",
    "مهر", "آبان", "آذر", "دی", "بهمن", "اسفند",
  ];
  var J_WEEK = ["ش", "ی", "د", "س", "چ", "پ", "ج"];
  var MIN_YEAR = 1300; // earliest selectable Jalali year
  //#endregion

  //#region Digits
  var PERSIAN = ["۰", "۱", "۲", "۳", "۴", "۵", "۶", "۷", "۸", "۹"];

  /** Rewrites the ASCII digits of a value as Persian ones. */
  function toPersian(value) {
    return String(value).replace(/\d/g, function (d) {
      return PERSIAN[Number(d)];
    });
  }
  //#endregion

  //#region Jalali <-> Gregorian (Borkowski)
  function div(a, b) {
    return ~~(a / b);
  }

  function mod(a, b) {
    return a - ~~(a / b) * b;
  }

  function jalCal(jy) {
    var breaks = [
      -61, 9, 38, 199, 426, 686, 756, 818, 1111, 1181, 1210,
      1635, 2060, 2097, 2192, 2262, 2324, 2394, 2456, 3178,
    ];
    var bl = breaks.length;
    var gy = jy + 621;
    var leapJ = -14;
    var jp = breaks[0];
    var jm;
    var jump = 0;
    var leap;
    var n;
    var i;

    for (i = 1; i < bl; i += 1) {
      jm = breaks[i];
      jump = jm - jp;
      if (jy < jm) break;
      leapJ = leapJ + div(jump, 33) * 8 + div(mod(jump, 33), 4);
      jp = jm;
    }
    n = jy - jp;
    leapJ = leapJ + div(n, 33) * 8 + div(mod(n, 33) + 3, 4);
    if (mod(jump, 33) === 4 && jump - n === 4) leapJ += 1;

    var leapG = div(gy, 4) - div((div(gy, 100) + 1) * 3, 4) - 150;
    var march = 20 + leapJ - leapG;

    if (jump - n < 6) n = n - jump + div(jump + 4, 33) * 33;
    leap = mod(mod(n + 1, 33) - 1, 4);
    if (leap === -1) leap = 4;

    return { leap: leap, gy: gy, march: march };
  }

  function g2d(gy, gm, gd) {
    var d =
      div((gy + div(gm - 8, 6) + 100100) * 1461, 4) +
      div(153 * mod(gm + 9, 12) + 2, 5) +
      gd -
      34840408;
    d = d - div(div(gy + 100100 + div(gm - 8, 6), 100) * 3, 4) + 752;
    return d;
  }

  function d2g(jdn) {
    var j, i, gd, gm, gy;
    j = 4 * jdn + 139361631;
    j = j + div(div(4 * jdn + 183187720, 146097) * 3, 4) * 4 - 3908;
    i = div(mod(j, 1461), 4) * 5 + 308;
    gd = div(mod(i, 153), 5) + 1;
    gm = mod(div(i, 153), 12) + 1;
    gy = div(j, 1461) - 100100 + div(8 - gm, 6);
    return { gy: gy, gm: gm, gd: gd };
  }

  function jIsLeap(jy) {
    return jalCal(jy).leap === 0;
  }

  function jMonthLen(jy, jm) {
    if (jm <= 6) return 31;
    if (jm <= 11) return 30;
    return jIsLeap(jy) ? 30 : 29;
  }

  function j2jdn(jy, jm, jd) {
    var r = jalCal(jy);
    return g2d(r.gy, 3, r.march) + (jm - 1) * 31 - div(jm, 7) * (jm - 7) + jd - 1;
  }

  /** Gregorian date → [jy, jm, jd]. */
  function g2j(gy, gm, gd) {
    var jdn = g2d(gy, gm, gd);
    var gYear = d2g(jdn).gy;
    var jy = gYear - 621;
    var r = jalCal(jy);
    var jdn1f = g2d(gYear, 3, r.march);
    var k = jdn - jdn1f;
    var jm, jd;

    if (k >= 0) {
      if (k <= 185) {
        jm = 1 + div(k, 31);
        jd = mod(k, 31) + 1;
        return [jy, jm, jd];
      }
      k -= 186;
    } else {
      jy -= 1;
      k += 179;
      if (r.leap === 1) k += 1;
    }

    jm = 7 + div(k, 30);
    jd = mod(k, 30) + 1;
    return [jy, jm, jd];
  }

  /** Jalali date → Gregorian date part of the ISO string the server reads. */
  function j2iso(jy, jm, jd) {
    var g = d2g(j2jdn(jy, jm, jd));
    return g.gy + "-" + pad2(g.gm) + "-" + pad2(g.gd);
  }
  //#endregion

  //#region Helpers
  function pad2(n) {
    return String(n).padStart(2, "0");
  }

  /** Today in the Jalali calendar, as [jy, jm, jd]. */
  function todayJalali() {
    var now = new Date();
    return g2j(now.getFullYear(), now.getMonth() + 1, now.getDate());
  }

  /** The Jalali day a stored ISO value names, or null when it is empty or unreadable. */
  function isoToJalali(iso) {
    var match = /^(\d{4})-(\d{2})-(\d{2})/.exec(String(iso || ""));
    if (!match) return null;
    return g2j(Number(match[1]), Number(match[2]), Number(match[3]));
  }

  /** The text the field shows for a Jalali day. */
  function jText(jy, jm, jd) {
    return toPersian(jy) + "/" + toPersian(pad2(jm)) + "/" + toPersian(pad2(jd));
  }
  //#endregion

  //#region Panel
  var panel = null; // one shared panel, reused by every field
  var active = null; // the input whose calendar is open

  /** Builds the shared panel once and wires the buttons that never change. */
  function ensurePanel() {
    if (panel) return panel;

    panel = document.createElement("div");
    panel.className = "card border shadow p-3";
    panel.dir = "rtl";
    panel.style.cssText = "position:fixed;z-index:2060;width:286px;display:none;";
    panel.innerHTML =
      '<div class="d-flex align-items-center justify-content-between mb-2">' +
      '<button type="button" class="btn btn-sm btn-icon btn-light" data-nav="prev" title="ماه قبل">‹</button>' +
      '<button type="button" class="btn btn-sm btn-light fw-bold px-2" data-label></button>' +
      '<button type="button" class="btn btn-sm btn-icon btn-light" data-nav="next" title="ماه بعد">›</button>' +
      "</div>" +
      '<div data-mode="days"></div>' +
      '<div data-mode="months" class="d-none"></div>' +
      '<div data-mode="years" class="d-none"></div>' +
      '<div class="d-flex align-items-center justify-content-between mt-2">' +
      '<button type="button" class="btn btn-sm btn-light-primary" data-today>امروز</button>' +
      '<button type="button" class="btn btn-sm btn-light-danger" data-clear>پاک کردن</button>' +
      "</div>";

    document.body.appendChild(panel);

    panel.querySelector('[data-nav="prev"]').addEventListener("click", function () {
      move(-1);
    });
    panel.querySelector('[data-nav="next"]').addEventListener("click", function () {
      move(1);
    });
    panel.querySelector("[data-label]").addEventListener("click", function () {
      if (!active) return;
      active.state.mode = active.state.mode === "days" ? "months" : "years";
      render();
    });
    panel.querySelector("[data-today]").addEventListener("click", function () {
      if (!active) return;
      var today = todayJalali();
      pick(today);
    });
    panel.querySelector("[data-clear]").addEventListener("click", function () {
      if (!active) return;
      setIso(active, "");
      close();
    });

    document.addEventListener("mousedown", function (event) {
      if (!isOpen()) return;
      if (panel.contains(event.target) || event.target === active) return;
      close();
    });

    document.addEventListener("keydown", function (event) {
      if (event.key === "Escape") close();
    });

    window.addEventListener("resize", close);

    return panel;
  }

  function isOpen() {
    return !!panel && panel.style.display !== "none";
  }

  /** Writes a Jalali day into the field, keeping its Gregorian value beside the label. */
  function pick(day) {
    if (!active) return;

    active._jalali.iso = j2iso(day[0], day[1], day[2]);
    active.value = jText(day[0], day[1], day[2]);
    active.state.selected = day;
    active.state.jy = day[0];
    active.state.jm = day[1];

    // The filter picker listens for "input" and re-queries on it; a native event reaches jQuery
    // listeners the same way a typed character does.
    active.dispatchEvent(new Event("input", { bubbles: true }));
    active.dispatchEvent(new Event("change", { bubbles: true }));

    close();
  }

  /** Opens the calendar under a field, on its stored day or on today. */
  function open(input) {
    ensurePanel();
    if (active && active !== input) active._jalali.state.mode = "days";
    active = input;

    var stored = isoToJalali(input._jalali.iso);
    var shown = stored || todayJalali();
    input.state.selected = stored;
    input.state.jy = shown[0];
    input.state.jm = shown[1];
    input.state.mode = "days";

    render();
    panel.style.display = "block";
    position(input);
  }

  function close() {
    if (!isOpen()) return;
    panel.style.display = "none";
    if (active) active.state.mode = "days";
    active = null;
  }

  /** Keeps the panel on the field, flipping above it when the viewport runs out of room. */
  function position(input) {
    var rect = input.getBoundingClientRect();
    var width = panel.offsetWidth || 286;
    var height = panel.offsetHeight || 340;

    var left = rect.left;
    if (left + width > window.innerWidth - 8) left = Math.max(8, window.innerWidth - width - 8);

    var top = rect.bottom + 6;
    if (top + height > window.innerHeight - 8) top = Math.max(8, rect.top - height - 6);

    panel.style.left = left + "px";
    panel.style.top = top + "px";
  }

  function move(step) {
    if (!active) return;
    var state = active.state;

    if (state.mode === "months") {
      state.jy += step;
    } else {
      state.jm += step;
      if (state.jm < 1) {
        state.jm = 12;
        state.jy -= 1;
      } else if (state.jm > 12) {
        state.jm = 1;
        state.jy += 1;
      }
    }
    render();
  }

  /** A day/period button of the panel, styled with the theme's own button classes. */
  function periodButton(text, selected) {
    var button = document.createElement("button");
    button.type = "button";
    // px-0 keeps a 7-column day cell readable; the months/years grids are wide enough anyway.
    button.className =
      "btn btn-sm w-100 px-0 " +
      (selected ? "btn-primary" : "btn-light btn-active-light-primary");
    button.textContent = text;
    return button;
  }
  //#endregion

  //#region Rendering
  /** Redraws the open calendar in its current mode. */
  function render() {
    if (!active) return;

    var state = active.state;
    var label = panel.querySelector("[data-label]");
    var days = panel.querySelector('[data-mode="days"]');
    var months = panel.querySelector('[data-mode="months"]');
    var years = panel.querySelector('[data-mode="years"]');

    days.classList.toggle("d-none", state.mode !== "days");
    months.classList.toggle("d-none", state.mode !== "months");
    years.classList.toggle("d-none", state.mode !== "years");

    if (state.mode === "days") {
      label.textContent = J_MONTHS[state.jm - 1] + " " + toPersian(state.jy);
      renderDays(days, state);
    } else if (state.mode === "months") {
      label.textContent = toPersian(state.jy);
      renderMonths(months, state);
    } else {
      label.textContent = "انتخاب سال";
      renderYears(years, state);
    }
  }

  function renderDays(container, state) {
    container.innerHTML = "";

    var grid = document.createElement("div");
    grid.style.cssText = "display:grid;grid-template-columns:repeat(7,1fr);gap:2px;";

    J_WEEK.forEach(function (name) {
      var head = document.createElement("span");
      head.className = "text-center text-muted fs-8 py-1";
      head.textContent = name;
      grid.appendChild(head);
    });

    // The first day of the month sits in its real weekday column.
    var firstJdn = j2jdn(state.jy, state.jm, 1);
    var startCol = (firstJdn % 7 + 2) % 7;
    for (var i = 0; i < startCol; i++) grid.appendChild(document.createElement("span"));

    var length = jMonthLen(state.jy, state.jm);
    for (var day = 1; day <= length; day++) {
      var selected =
        !!state.selected &&
        state.selected[0] === state.jy &&
        state.selected[1] === state.jm &&
        state.selected[2] === day;

      var button = periodButton(toPersian(day), selected);
      button.addEventListener(
        "click",
        (function (d) {
          return function () {
            pick([state.jy, state.jm, d]);
          };
        })(day),
      );
      grid.appendChild(button);
    }

    container.appendChild(grid);
  }

  function renderMonths(container, state) {
    container.innerHTML = "";

    var grid = document.createElement("div");
    grid.style.cssText = "display:grid;grid-template-columns:repeat(3,1fr);gap:4px;";

    J_MONTHS.forEach(function (name, index) {
      var button = periodButton(name, state.jm === index + 1);
      button.addEventListener("click", function () {
        state.jm = index + 1;
        state.mode = "days";
        render();
      });
      grid.appendChild(button);
    });

    container.appendChild(grid);
  }

  function renderYears(container, state) {
    container.innerHTML = "";

    var grid = document.createElement("div");
    grid.style.cssText =
      "display:grid;grid-template-columns:repeat(4,1fr);gap:4px;max-height:190px;overflow:auto;";

    var current = todayJalali()[0];
    for (var year = current; year >= MIN_YEAR; year--) {
      var button = periodButton(toPersian(year), state.jy === year);
      button.addEventListener(
        "click",
        (function (value) {
          return function () {
            state.jy = value;
            state.mode = "months";
            render();
          };
        })(year),
      );
      grid.appendChild(button);
    }

    container.appendChild(grid);

    var selected = grid.querySelector(".btn-primary");
    if (selected) selected.scrollIntoView({ block: "nearest" });
  }
  //#endregion

  //#region Field API
  /** Writes a stored value (ISO or empty) into an attached field without opening it. */
  function setIso(input, iso) {
    var day = isoToJalali(iso);

    input._jalali.iso = day ? String(iso).slice(0, 10) : "";
    input.value = day ? jText(day[0], day[1], day[2]) : "";
    input.state.selected = day;

    if (day) {
      input.state.jy = day[0];
      input.state.jm = day[1];
    }
  }

  /**
   * Turns a field into a Jalali date field. The value it holds is the label; the server value stays
   * on `input._jalali.iso`, so nothing else in the page has to know about the calendar.
   * @param {HTMLInputElement} input a text field; typed input is not parsed.
   */
  function attach(input) {
    if (!input || input._jalali) return;

    input._jalali = {
      iso: "",
      open: function () {
        open(input);
      },
      close: close,
      getIso: function () {
        return input._jalali.iso;
      },
      setIso: function (iso) {
        setIso(input, iso);
      },
    };

    input.state = { jy: todayJalali()[0], jm: todayJalali()[1], selected: null, mode: "days" };

    // The calendar owns the value: a half-typed Persian date could not be turned into a day.
    input.setAttribute("autocomplete", "off");
    input.setAttribute("readonly", "readonly");
    input.classList.add("jalali-date-field");

    input.addEventListener("click", function () {
      if (isOpen() && active === input) close();
      else open(input);
    });
    input.addEventListener("keydown", function (event) {
      if (event.key === "Enter" || event.key === " ") {
        event.preventDefault();
        open(input);
      }
      if (event.key === "Escape") close();
    });
  }

  window.JalaliDatePicker = {
    attach: attach,
    open: function (input) {
      attach(input);
      open(input);
    },
    close: close,
    setValue: function (input, iso) {
      if (!input) return;
      attach(input);
      setIso(input, iso);
    },
    getValue: function (input) {
      if (!input) return "";
      return input._jalali ? input._jalali.iso : "";
    },
    today: todayJalali,
  };
  //#endregion
})(window, document);
