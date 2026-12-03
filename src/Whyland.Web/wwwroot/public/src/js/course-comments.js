//#region Course Comments
/**
 * Public comments: shows the reply form of the comment a reader picked, hides it again on
 * cancel, and asks for confirmation before an author removes their own comment.
 * Nothing here talks to the server: every action is a normal form POST handled by
 * CoursesController or BlogController, so the page still works with this script unavailable
 * apart from the reply toggle and the confirmation.
 */
(function () {
  "use strict";

  /** Opens the reply form that belongs to one comment and closes the others. */
  function openReply(button) {
    var targetId = button.getAttribute("data-target");
    var target = targetId ? document.getElementById(targetId) : null;
    if (!target) return;

    document.querySelectorAll(".comment-reply-form").forEach(function (form) {
      if (form !== target) form.classList.add("hidden");
    });

    target.classList.remove("hidden");
    button.setAttribute("aria-expanded", "true");

    var textarea = target.querySelector("textarea");
    if (textarea) textarea.focus();
  }

  /** Hides a reply form and moves the focus back to the button that opened it. */
  function closeReply(form) {
    form.classList.add("hidden");

    var toggle = document.querySelector(
      '.comment-reply-toggle[data-target="' + form.id + '"]',
    );
    if (toggle) {
      toggle.setAttribute("aria-expanded", "false");
      toggle.focus();
    }
  }

  var deleteModal = document.getElementById("comment-delete-modal");
  var deleteDesc = document.getElementById("comment-delete-modal-desc");
  var deleteConfirmBtn = document.getElementById("comment-delete-confirm");
  var deleteCancelBtn = document.getElementById("comment-delete-cancel");
  var pendingDeleteForm = null;
  var lastFocusedElement = null;
  var defaultDeleteDesc = deleteDesc ? deleteDesc.textContent : "";

  /** Opens the custom delete confirmation modal for a comment delete form. */
  function openDeleteModal(form, trigger) {
    if (!deleteModal) return;

    pendingDeleteForm = form;
    lastFocusedElement = trigger || document.activeElement;

    if (deleteDesc) {
      var customText = form.getAttribute("data-confirm");
      deleteDesc.textContent = customText
        ? customText + " در صورت وجود پاسخ، پاسخ‌های زیر آن نیز حذف خواهند شد."
        : defaultDeleteDesc;
    }

    if (deleteConfirmBtn) deleteConfirmBtn.disabled = false;

    deleteModal.hidden = false;
    deleteModal.classList.remove("hidden");
    deleteModal.classList.add("flex");
    document.body.style.overflow = "hidden";

    if (deleteCancelBtn) deleteCancelBtn.focus();
  }

  /** Hides the delete confirmation modal and restores page scroll and focus. */
  function closeDeleteModal() {
    if (!deleteModal || deleteModal.hidden) return;

    deleteModal.classList.add("hidden");
    deleteModal.classList.remove("flex");
    deleteModal.hidden = true;
    document.body.style.overflow = "";
    pendingDeleteForm = null;

    if (lastFocusedElement && typeof lastFocusedElement.focus === "function") {
      lastFocusedElement.focus();
    }
    lastFocusedElement = null;
  }

  document.addEventListener("click", function (event) {
    var toggle = event.target.closest(".comment-reply-toggle");
    if (toggle) {
      openReply(toggle);
      return;
    }

    var cancel = event.target.closest(".comment-reply-cancel");
    if (cancel) {
      var form = cancel.closest(".comment-reply-form");
      if (form) closeReply(form);
      return;
    }

    if (event.target.closest("[data-comment-delete-close]")) {
      closeDeleteModal();
    }
  });

  document.addEventListener("keydown", function (event) {
    if (event.key === "Escape" && deleteModal && !deleteModal.hidden) {
      closeDeleteModal();
    }
  });

  if (deleteConfirmBtn) {
    deleteConfirmBtn.addEventListener("click", function () {
      if (!pendingDeleteForm) return;
      var formToSubmit = pendingDeleteForm;
      deleteConfirmBtn.disabled = true;
      closeDeleteModal();
      HTMLFormElement.prototype.submit.call(formToSubmit);
    });
  }

  document.querySelectorAll(".comment-delete-form").forEach(function (form) {
    form.addEventListener("submit", function (event) {
      if (!deleteModal) return;
      event.preventDefault();
      var submitButton = form.querySelector('button[type="submit"]');
      openDeleteModal(form, submitButton);
    });
  });
})();
//#endregion
