(function (window, $) {
  "use strict";

  var STATUS_INFO = {
    1: { label: "جدید (منتظر پاسخ)", cls: "badge-light-warning" },
    2: { label: "پاسخ داده‌شده", cls: "badge-light-success" },
    3: { label: "پاسخ کاربر", cls: "badge-light-danger" },
    4: { label: "بسته شده", cls: "badge-light-secondary" },
  };

  var PRIORITY_INFO = {
    1: { label: "کم", cls: "badge-light-info" },
    2: { label: "عادی", cls: "badge-light-primary" },
    3: { label: "فوری", cls: "badge-light-danger" },
  };

  function token() {
    return $('input[name="__RequestVerificationToken"]').val();
  }

  function formatBytes(bytes) {
    if (bytes >= 1024 * 1024) return (bytes / (1024 * 1024)).toFixed(1) + " MB";
    return Math.max(1, Math.round(bytes / 1024)) + " KB";
  }

  function scrollToBottom() {
    var box = document.getElementById("adminThreadMessages");
    if (box) box.scrollTop = box.scrollHeight;
  }

  function dressTransferSelect($el, searchThreshold) {
    if (!$el.length || typeof AdminTable === "undefined") return;
    AdminTable.modalSelect2($el, {
      dropdownParent: $("#kt_modal_transfer_ticket"),
      allowClear: false,
      minimumResultsForSearch: searchThreshold || 6,
      containerCssClass: "kt-filter-select2",
      dropdownCssClass: "kt-filter-select2",
    });
  }

  function updateBadges(status, priority) {
    var st = STATUS_INFO[status];
    if (st) {
      $("#headerStatusBadge")
        .attr("class", "badge " + st.cls + " fs-7")
        .text(st.label);
    }
    var pr = PRIORITY_INFO[priority];
    if (pr) {
      $("#headerPriorityBadge")
        .attr("class", "badge " + pr.cls + " fs-7")
        .text("اولویت: " + pr.label);
      $("#manualPrioritySelect").val(String(priority)).trigger("change.select2");
    }

    var closed = Number(status) === 4;
    $("#adminReplyBoxWrap").toggleClass("d-none", closed);
    $("#adminTicketControls").toggleClass("d-none", closed);
    $("#adminClosedNotice").toggleClass("d-none", !closed);
  }

  function appendMessageDom(message, createdAtJalali) {
    if (!message || !message.id) return;
    if ($('#adminThreadMessages [data-message-id="' + message.id + '"]').length > 0) return;

    var $container = $("#adminThreadMessages");

    if (Number(message.type) === 2) {
      var $sys = $('<div class="d-flex justify-content-center my-2">').attr("data-message-id", message.id);
      var $inner = $('<div class="bg-light-info text-gray-800 border border-info border-dashed rounded-3 px-4 py-2 fs-7 text-center">');
      $inner.append('<i class="ki-duotone ki-arrows-loop fs-5 text-info me-1 align-middle"><span class="path1"></span><span class="path2"></span></i>');
      $inner.append($('<span class="fw-semibold">').text(message.body));
      $inner.append($('<span class="text-muted ms-2 fs-8">').text("(" + (createdAtJalali || "") + ")"));
      $sys.append($inner);
      $container.append($sys);
      scrollToBottom();
      return;
    }

    var boxCls = message.isStaff
      ? "bg-light-primary border border-primary border-opacity-25 ms-auto"
      : "bg-light border border-gray-300 me-auto";

    var $bubble = $('<div class="p-5 rounded-3 ' + boxCls + '" style="max-width:85%;min-width:260px;">').attr("data-message-id", message.id);
    var $head = $('<div class="d-flex align-items-center justify-content-between gap-4 mb-2">');
    var $who = $('<div class="d-flex align-items-center gap-2">').append(
      $('<span class="fw-bold text-gray-900 fs-6">').text(message.authorDisplayName)
    );
    $who.append(
      message.isStaff
        ? '<span class="badge badge-primary badge-sm">پشتیبانی</span>'
        : '<span class="badge badge-light-dark badge-sm">کاربر</span>'
    );
    $head.append($who).append($('<span class="text-muted fs-8">').text(createdAtJalali || ""));
    $bubble.append($head);
    $bubble.append($('<div class="text-gray-800 fs-6 lh-lg" style="white-space:pre-wrap;">').text(message.body));

    if (message.attachments && message.attachments.length) {
      var $files = $('<div class="d-flex flex-wrap gap-2 mt-4 pt-3 border-top border-gray-300">');
      message.attachments.forEach(function (att) {
        var routeHolder = document.getElementById("adminTicketRoot");
        var attachmentPrefix = routeHolder ? (routeHolder.getAttribute("data-attachment-url-prefix") || "") : "";

        var $a = $('<a target="_blank" rel="noopener" class="btn btn-sm btn-light-dark d-inline-flex align-items-center gap-2">')
          .attr("href", attachmentPrefix + encodeURIComponent(att.id));
        $a.append('<i class="ki-duotone ki-paper-clip fs-4"></i>');
        $a.append($('<span class="text-truncate" style="max-width:180px;">').text(att.fileName));
        $a.append($('<span class="text-muted fs-8" dir="ltr">').text("(" + formatBytes(att.size) + ")"));
        $files.append($a);
      });
      $bubble.append($files);
    }

    $container.append($bubble);
    scrollToBottom();
  }

  $(function () {
    scrollToBottom();
    var init = window.WHYLAND_ADMIN_TICKET_INIT || {};
    var deptOptions = [];
    try {
      var rawJson = document.getElementById("transferDepartmentOptionsJson");
      if (rawJson) deptOptions = JSON.parse(rawJson.textContent || "[]");
    } catch (e) {
      deptOptions = [];
    }

    if ($("#manualPrioritySelect").length && typeof AdminTable !== "undefined") {
      AdminTable.filterSelect2($("#manualPrioritySelect"), {
        width: "100%",
        allowClear: false,
        minimumResultsForSearch: Infinity,
      });
    }

    if ($("#transferPrioritySelect").length) {
      dressTransferSelect($("#transferPrioritySelect"), Infinity);
    }

    function populateTransferTopics(selectedDeptId, preferredTopicId) {
      var $topicSel = $("#transferTopicSelect");
      if ($topicSel.data("select2")) {
        $topicSel.select2("destroy");
      }
      $topicSel.empty();

      var dept = deptOptions.find(function (d) { return Number(d.id) === Number(selectedDeptId); });
      if (dept && dept.topics && dept.topics.length) {
        dept.topics.forEach(function (tp) {
          $topicSel.append($("<option>").val(tp.id).text(tp.title).attr("data-priority", tp.priority));
        });

        if (preferredTopicId && dept.topics.some(function (t) { return Number(t.id) === Number(preferredTopicId); })) {
          $topicSel.val(String(preferredTopicId));
        }
      }

      dressTransferSelect($topicSel, 6);

      var chosenPriority = $topicSel.find("option:selected").attr("data-priority");
      if (chosenPriority) {
        $("#transferPrioritySelect").val(String(chosenPriority)).trigger("change.select2");
      }
    }

    if (deptOptions.length && $("#transferDeptSelect").length) {
      var $deptSel = $("#transferDeptSelect").empty();
      deptOptions.forEach(function (d) {
        $deptSel.append($("<option>").val(d.id).text(d.name));
      });
      if (deptOptions.some(function (d) { return Number(d.id) === Number(init.departmentId); })) {
        $deptSel.val(String(init.departmentId));
      }
      dressTransferSelect($deptSel, 6);
      populateTransferTopics(Number($deptSel.val()), init.topicId);

      $deptSel.on("change", function () {
        populateTransferTopics(Number($(this).val()), null);
      });
      $("#transferTopicSelect").on("change", function () {
        var pr = $(this).find("option:selected").attr("data-priority");
        if (pr) $("#transferPrioritySelect").val(String(pr)).trigger("change.select2");
      });
    }

    $("#adminReplyForm").on("submit", function (e) {
      e.preventDefault();
      var body = $.trim($("#replyBody").val());
      if (!body) {
        toastr.error("متن پاسخ الزامی است.", "خطا");
        return;
      }

      var files = $("#replyAttachments")[0].files;
      if (files && files.length > 3) {
        toastr.error("در هر پیام حداکثر ۳ فایل پیوست مجاز است.", "خطا");
        return;
      }

      var formData = new FormData();
      formData.append("body", body);
      if (files) {
        for (var i = 0; i < files.length; i++) formData.append("attachments", files[i]);
      }

      var btn = document.getElementById("sendReplyBtn");
      btn.setAttribute("data-kt-indicator", "on");
      btn.disabled = true;

      $.ajax({
        url: "?handler=Reply",
        type: "POST",
        headers: { RequestVerificationToken: token() },
        data: formData,
        processData: false,
        contentType: false,
      })
        .done(function (res) {
          if (res && res.isSuccess) {
            $("#replyBody").val("");
            $("#replyAttachments").val("");
            appendMessageDom(res.data, res.createdAtJalali);
            updateBadges(2, Number($("#manualPrioritySelect").val()) || init.priority);
            toastr.success("پاسخ شما ثبت شد.", "موفق");
          } else {
            toastr.error((res && res.message) || "ثبت پاسخ انجام نشد.", "خطا");
          }
        })
        .fail(function (xhr) {
          toastr.error((xhr.responseJSON && xhr.responseJSON.message) || "خطا در ارسال پاسخ.", "خطا");
        })
        .always(function () {
          btn.removeAttribute("data-kt-indicator");
          btn.disabled = false;
        });
    });

    $("#savePriorityBtn").on("click", function () {
      var pr = Number($("#manualPrioritySelect").val());
      $.ajax({
        url: "?handler=ChangePriority",
        type: "POST",
        headers: { RequestVerificationToken: token() },
        data: { priority: pr },
      })
        .done(function (res) {
          if (res && res.isSuccess) {
            init.priority = pr;
            var pInfo = PRIORITY_INFO[pr];
            if (pInfo) {
              $("#headerPriorityBadge").attr("class", "badge " + pInfo.cls + " fs-7").text("اولویت: " + pInfo.label);
            }
            toastr.success("اولویت تیکت تغییر یافت.", "موفق");
          } else {
            toastr.error((res && res.message) || "تغییر اولویت انجام نشد.", "خطا");
          }
        })
        .fail(function (xhr) {
          toastr.error((xhr.responseJSON && xhr.responseJSON.message) || "خطا در تغییر اولویت.", "خطا");
        });
    });

    $("#confirmTransferBtn").on("click", function () {
      var targetDeptId = Number($("#transferDeptSelect").val());
      var targetTopicId = Number($("#transferTopicSelect").val());
      var overridePriority = Number($("#transferPrioritySelect").val());

      var btn = document.getElementById("confirmTransferBtn");
      btn.setAttribute("data-kt-indicator", "on");
      btn.disabled = true;

      $.ajax({
        url: "?handler=Transfer",
        type: "POST",
        headers: { RequestVerificationToken: token() },
        data: {
          targetDepartmentId: targetDeptId,
          targetTopicId: targetTopicId,
          overridePriority: overridePriority,
        },
      })
        .done(function (res) {
          if (res && res.isSuccess) {
            AdminCrud.Utils.hideModal("kt_modal_transfer_ticket");

            var deptText = $("#transferDeptSelect option:selected").text();
            var topicText = $("#transferTopicSelect option:selected").text();
            $("#sidebarDeptName").text(deptText);
            $("#sidebarTopicTitle").text(topicText);
            init.departmentId = targetDeptId;
            init.topicId = targetTopicId;
            init.priority = overridePriority;
            appendMessageDom(res.data, res.createdAtJalali);
            var pInfo = PRIORITY_INFO[overridePriority];
            if (pInfo) {
              $("#headerPriorityBadge").attr("class", "badge " + pInfo.cls + " fs-7").text("اولویت: " + pInfo.label);
              $("#manualPrioritySelect").val(String(overridePriority)).trigger("change.select2");
            }
            toastr.success("تیکت با موفقیت ارجاع داده شد.", "موفق");
          } else {
            toastr.error((res && res.message) || "ارجاع انجام نشد.", "خطا");
          }
        })
        .fail(function (xhr) {
          toastr.error((xhr.responseJSON && xhr.responseJSON.message) || "خطا در ارجاع تیکت.", "خطا");
        })
        .always(function () {
          btn.removeAttribute("data-kt-indicator");
          btn.disabled = false;
        });
    });

    $("#confirmCloseTicketBtn").on("click", function () {
      var btn = document.getElementById("confirmCloseTicketBtn");
      btn.setAttribute("data-kt-indicator", "on");
      btn.disabled = true;

      $.ajax({
        url: "?handler=Close",
        type: "POST",
        headers: { RequestVerificationToken: token() },
      })
        .done(function (res) {
          if (res && res.isSuccess) {
            AdminCrud.Utils.hideModal("kt_modal_close_ticket");
            updateBadges(4, init.priority);
            toastr.success("تیکت بسته شد.", "موفق");
          } else {
            toastr.error((res && res.message) || "بستن تیکت انجام نشد.", "خطا");
          }
        })
        .fail(function (xhr) {
          toastr.error((xhr.responseJSON && xhr.responseJSON.message) || "خطا در بستن تیکت.", "خطا");
        })
        .always(function () {
          btn.removeAttribute("data-kt-indicator");
          btn.disabled = false;
        });
    });

    // Listen to global SignalR events dispatched by support-realtime.js
    document.addEventListener("whyland:ticket-message", function (ev) {
      var payload = ev.detail;
      if (!payload || String(payload.ticketId).toLowerCase() !== String(init.ticketId).toLowerCase()) return;
      appendMessageDom(payload.message, payload.messageCreatedAtJalali);
      updateBadges(payload.status, payload.priority);
      if (payload.departmentName) $("#sidebarDeptName").text(payload.departmentName);
      if (payload.topicTitle) $("#sidebarTopicTitle").text(payload.topicTitle);
      if (payload.lastMessageAtJalali) $("#sidebarLastActivity").text(payload.lastMessageAtJalali);
    });

    document.addEventListener("whyland:ticket-state", function (ev) {
      var payload = ev.detail;
      if (!payload || String(payload.ticketId).toLowerCase() !== String(init.ticketId).toLowerCase()) return;
      updateBadges(payload.status, payload.priority);
    });
  });
})(window, jQuery);
