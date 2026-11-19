/* =========================================================
 * admin-trash.js — shared actions of the «سطل اشغال» pages
 * Dependencies: jQuery, Bootstrap 5, toastr, admin-table.js
 *
 * Every trash page is the live listing restricted to soft-deleted rows, so its table, filter
 * picker and details modal are page-specific while these two actions are not: restoring clears the
 * deletion stamp (the row returns to the live list), and the permanent delete removes it for good.
 * The modals themselves are the shared Pages/Shared/_TrashModals partial.
 * ========================================================= */
(function (window, $) {
  "use strict";

  var config = null;
  var target = { id: null, name: "" };

  /** Puts the busy indicator on a confirmation button while its request is in flight. */
  function setBusy(buttonId, busy) {
    var button = document.getElementById(buttonId);
    if (!button) return;

    if (busy) {
      button.setAttribute("data-kt-indicator", "on");
      button.disabled = true;
    } else {
      button.removeAttribute("data-kt-indicator");
      button.disabled = false;
    }
  }

  function openRestore(id, name) {
    target = { id: id, name: name || "" };
    $("#trash-restore-name").text(target.name);
    AdminCrud.Utils.showModal("kt_modal_trash_restore");
  }

  function openPurge(id, name) {
    target = { id: id, name: name || "" };
    $("#trash-purge-name").text(target.name);
    AdminCrud.Utils.showModal("kt_modal_trash_purge");
  }

  function confirmRestore() {
    if (!config || target.id === null) return;

    setBusy("trash-restore-confirm", true);

    AdminTable.postHandler(config.restoreHandler, { id: target.id })
      .done(function () {
        setBusy("trash-restore-confirm", false);
        AdminCrud.Utils.hideModal("kt_modal_trash_restore");
        toastr.success(
          config.restoredMessage || "مورد با موفقیت بازگردانی شد.",
          "موفق",
        );
        config.onChanged();
      })
      .fail(function (xhr) {
        setBusy("trash-restore-confirm", false);
        toastr.error(
          AdminTable.serverMessage(xhr, "خطا در بازگردانی."),
          "خطا",
        );
      });
  }

  function confirmPurge() {
    if (!config || target.id === null) return;

    setBusy("trash-purge-confirm", true);

    AdminTable.postHandler(config.purgeHandler, { id: target.id })
      .done(function () {
        setBusy("trash-purge-confirm", false);
        AdminCrud.Utils.hideModal("kt_modal_trash_purge");
        toastr.success(
          config.purgedMessage || "مورد برای همیشه حذف شد.",
          "موفق",
        );
        config.onChanged();
      })
      .fail(function (xhr) {
        setBusy("trash-purge-confirm", false);
        toastr.error(
          AdminTable.serverMessage(xhr, "خطا در حذف دائمی."),
          "خطا",
        );
      });
  }

  // Public API. The markup calls the two confirm functions from onclick attributes.
  window.AdminTrash = {
    /** Stores the page's endpoints and the callback run after every successful action. */
    init: function (options) {
      config = options || {};
    },
    openRestore: openRestore,
    openPurge: openPurge,
    confirmRestore: confirmRestore,
    confirmPurge: confirmPurge,
  };
})(window, jQuery);
