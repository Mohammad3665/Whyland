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
    }
  });

  // The delete form carries the question in data-confirm, so the wording stays in the markup.
  document.querySelectorAll(".comment-delete-form").forEach(function (form) {
    form.addEventListener("submit", function (event) {
      var question = form.getAttribute("data-confirm") || "این دیدگاه حذف شود؟";
      if (!window.confirm(question)) event.preventDefault();
    });
  });
})();
//#endregion
