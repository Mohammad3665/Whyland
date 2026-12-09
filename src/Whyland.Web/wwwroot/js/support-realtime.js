(function (window, document) {
  "use strict";

  function toPersianDigits(val) {
    return String(val).replace(/\d/g, function (d) {
      return "۰۱۲۳۴۵۶۷۸۹"[Number(d)];
    });
  }

  function updateBadgeElements(selector, count, usePersianDigits) {
    var nodes = document.querySelectorAll(selector);
    if (!nodes.length) return;
    var num = Number(count) || 0;
    var text = usePersianDigits ? toPersianDigits(num) : String(num);

    nodes.forEach(function (el) {
      el.textContent = text;
      if (num > 0) {
        el.classList.remove("hidden", "d-none");
      } else {
        if (el.hasAttribute("data-staff-ticket-badge")) {
          el.classList.add("d-none");
        } else {
          el.classList.add("hidden");
        }
      }
    });
  }

  function activeTicketId() {
    var el = document.querySelector("[data-ticket-id]");
    return el ? el.getAttribute("data-ticket-id") : null;
  }

  function shouldConnect() {
    if (typeof window.signalR === "undefined") return false;
    return !!(
      document.querySelector("[data-support-authenticated='1']") ||
      document.querySelector("[data-staff-ticket-badge]") ||
      document.querySelector("[data-customer-ticket-badge]") ||
      document.querySelector("[data-ticket-id]")
    );
  }

  function boot() {
    if (!shouldConnect()) return;

    var hubRoot = document.querySelector("[data-support-hub-url]");
    var hubUrl = hubRoot ? hubRoot.getAttribute("data-support-hub-url") : "";

    if (!hubUrl) return;

    var connection = new window.signalR.HubConnectionBuilder()
      .withUrl(hubUrl)
      .withAutomaticReconnect([0, 2000, 5000, 10000])
      .build();

    connection.on("CustomerTicketBadgeUpdated", function (count) {
      updateBadgeElements("[data-customer-ticket-badge]", count, true);
    });

    connection.on("SupportStaffBadgeUpdated", function (count) {
      updateBadgeElements("[data-staff-ticket-badge]", count, true);
    });

    connection.on("SupportInboxUpdated", function (payload) {
      document.dispatchEvent(new CustomEvent("whyland:support-inbox-updated", { detail: payload || {} }));
    });

    connection.on("TicketMessageReceived", function (payload) {
      document.dispatchEvent(new CustomEvent("whyland:ticket-message", { detail: payload }));
    });

    connection.on("TicketStateChanged", function (payload) {
      document.dispatchEvent(new CustomEvent("whyland:ticket-state", { detail: payload }));
    });

    function joinCurrentTicketIfAny() {
      var tid = activeTicketId();
      if (tid) {
        connection.invoke("JoinTicketThread", tid).catch(function () {});
      }
    }

    connection.onreconnected(function () {
      joinCurrentTicketIfAny();
    });

    connection
      .start()
      .then(function () {
        joinCurrentTicketIfAny();
      })
      .catch(function () {});

    window.WhylandSupportHub = connection;
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", boot);
  } else {
    boot();
  }
})(window, document);
