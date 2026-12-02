/* =========================================================
 * admin-search.js — live header global search for the admin panel
 * Dependencies: Metronic KTMenu (optional dropdown host; falls back to CSS .show),
 *               mounted header markup `#kt_admin_global_search`.
 *
 * Queries `/Admin/Home?handler=GlobalSearch` with a short debounce, limits categories to the
 * signed-in staff user's permissions and saved preferences (`localStorage`), persists recent
 * searches locally, and navigates directly into pre-filtered module tables with modal auto-open.
 * ========================================================= */
(function (window, document) {
  "use strict";

  //#region Constants
  var RECENT_STORAGE_KEY = "whyland_admin_search_recent";
  var SCOPES_STORAGE_KEY = "whyland_admin_search_scopes";
  var MAX_RECENT_QUERIES = 6;
  var MIN_QUERY_LENGTH = 2;
  var DEBOUNCE_DELAY_MS = 280;
  //#endregion

  /**
   * Initializes the admin global search controller once the header DOM is ready.
   * Exits silently when the user holds no view permissions and the widget is omitted.
   */
  function initAdminGlobalSearch() {
    var root = document.getElementById("kt_admin_global_search");
    if (!root) return;

    var searchUrl = root.getAttribute("data-search-url") || "";
    var toggleEl = document.getElementById("kt_admin_global_search_toggle");
    var contentEl = root.querySelector('[data-kt-search-element="content"]');
    var wrapperEl = root.querySelector('[data-kt-search-element="wrapper"]');
    var formEl = root.querySelector('[data-kt-search-element="form"]');
    var inputEl = document.getElementById("adminGlobalSearchInput");
    var spinnerEl = root.querySelector('[data-kt-search-element="spinner"]');
    var clearEl = root.querySelector('[data-kt-search-element="clear"]');
    var toolbarEl = root.querySelector('[data-kt-search-element="toolbar"]');
    var prefsShowEl = root.querySelector('[data-kt-search-element="preferences-show"]');
    var prefsFormEl = root.querySelector('[data-kt-search-element="preferences"]');
    var prefsDismissEl = root.querySelector('[data-kt-search-element="preferences-dismiss"]');
    var resultsEl = root.querySelector('[data-kt-search-element="results"]');
    var resultsListEl = document.getElementById("adminSearchResultsList");
    var mainEl = root.querySelector('[data-kt-search-element="main"]');
    var recentSectionEl = document.getElementById("adminSearchRecentSection");
    var recentListEl = document.getElementById("adminSearchRecentList");
    var clearHistoryBtn = document.getElementById("adminSearchClearHistoryBtn");
    var emptyEl = root.querySelector('[data-kt-search-element="empty"]');

    if (!searchUrl || !contentEl || !wrapperEl || !inputEl || !resultsEl || !resultsListEl || !mainEl || !emptyEl) {
      return;
    }

    var scopeCheckboxes = Array.prototype.slice.call(root.querySelectorAll("[data-admin-search-scope]"));
    var availableScopes = scopeCheckboxes
      .map(function (cb) { return cb.getAttribute("data-admin-search-scope"); })
      .filter(Boolean);

    //#region State
    var debounceTimer = null;
    var activeAbortController = null;
    var requestSequence = 0;
    var lastExecutedQuery = "";
    var enabledScopes = loadEnabledScopes(availableScopes);
    var menuObject = typeof window.KTMenu !== "undefined" ? new window.KTMenu(contentEl) : null;
    //#endregion

    //#region Dropdown helpers
    /**
     * Checks whether the global search dropdown menu is currently open.
     *
     * @returns {boolean} True when the dropdown content element has the active `show` class.
     */
    function isDropdownOpen() {
      return contentEl.classList.contains("show") || root.classList.contains("show");
    }

    /**
     * Opens the header search dropdown and moves focus to the search input.
     */
    function openDropdown() {
      if (menuObject) {
        if (typeof window.KTMenu.hideDropdowns === "function") {
          window.KTMenu.hideDropdowns(root);
        }
        menuObject.show(root);
      } else {
        root.classList.add("show", "menu-dropdown");
        contentEl.classList.add("show");
        if (toggleEl) toggleEl.classList.add("active", "show");
      }

      window.setTimeout(function () {
        inputEl.focus();
      }, 40);
    }

    /**
     * Closes the header search dropdown menu.
     */
    function closeDropdown() {
      if (menuObject) {
        menuObject.hide(root);
      } else {
        root.classList.remove("show", "menu-dropdown");
        contentEl.classList.remove("show");
        if (toggleEl) toggleEl.classList.remove("active", "show");
      }
    }
    //#endregion

    //#region LocalStorage helpers
    /**
     * Reads saved scope preferences from `localStorage`, defaulting to all permitted scopes.
     *
     * @param {string[]} permitted Scopes rendered for the current user's permissions.
     * @returns {string[]} Active canonical scope keys.
     */
    function loadEnabledScopes(permitted) {
      if (!permitted.length) return [];
      try {
        var raw = window.localStorage.getItem(SCOPES_STORAGE_KEY);
        if (!raw) return permitted.slice();
        var parsed = JSON.parse(raw);
        if (!Array.isArray(parsed)) return permitted.slice();

        var filtered = parsed.filter(function (key) {
          return permitted.indexOf(key) !== -1;
        });
        return filtered.length ? filtered : permitted.slice();
      } catch (e) {
        return permitted.slice();
      }
    }

    /**
     * Persists selected search scope preferences to `localStorage`.
     *
     * @param {string[]} scopes Active canonical scope keys.
     */
    function saveEnabledScopes(scopes) {
      try {
        window.localStorage.setItem(SCOPES_STORAGE_KEY, JSON.stringify(scopes));
      } catch (e) {
        // Ignore storage quota or private-mode failures.
      }
    }

    /**
     * Synchronizes preference switch inputs with the currently active `enabledScopes`.
     */
    function syncScopeCheckboxes() {
      scopeCheckboxes.forEach(function (checkbox) {
        var key = checkbox.getAttribute("data-admin-search-scope");
        checkbox.checked = enabledScopes.indexOf(key) !== -1;
      });
    }

    /**
     * Loads the list of recently used global search phrases from `localStorage`.
     *
     * @returns {string[]} Ordered list starting with the most recent query.
     */
    function loadRecentQueries() {
      try {
        var raw = window.localStorage.getItem(RECENT_STORAGE_KEY);
        if (!raw) return [];
        var parsed = JSON.parse(raw);
        if (!Array.isArray(parsed)) return [];
        return parsed.filter(function (item) {
          return typeof item === "string" && item.trim().length >= MIN_QUERY_LENGTH;
        });
      } catch (e) {
        return [];
      }
    }

    /**
     * Persists the given query at the front of the recent searches list.
     *
     * @param {string} query Search text to remember.
     */
    function addRecentQuery(query) {
      var trimmed = (query || "").trim();
      if (trimmed.length < MIN_QUERY_LENGTH) return;

      var recent = loadRecentQueries().filter(function (existing) {
        return existing.toLowerCase() !== trimmed.toLowerCase();
      });
      recent.unshift(trimmed);
      if (recent.length > MAX_RECENT_QUERIES) {
        recent = recent.slice(0, MAX_RECENT_QUERIES);
      }

      try {
        window.localStorage.setItem(RECENT_STORAGE_KEY, JSON.stringify(recent));
      } catch (e) {
        // Ignore storage errors cleanly.
      }
      renderRecentQueries();
    }

    /**
     * Removes a single query from recent history.
     *
     * @param {string} query Query text to delete.
     */
    function removeRecentQuery(query) {
      var recent = loadRecentQueries().filter(function (existing) {
        return existing !== query;
      });
      try {
        window.localStorage.setItem(RECENT_STORAGE_KEY, JSON.stringify(recent));
      } catch (e) {
        // Ignore storage errors cleanly.
      }
      renderRecentQueries();
    }

    /**
     * Clears all stored recent global search entries.
     */
    function clearRecentQueries() {
      try {
        window.localStorage.removeItem(RECENT_STORAGE_KEY);
      } catch (e) {
        // Ignore storage errors cleanly.
      }
      renderRecentQueries();
    }
    //#endregion

    //#region View state helpers
    /**
     * Updates the top-right input indicator (`spinner`, `clear`, or `toolbar`).
     *
     * @param {boolean} isLoading True while a network search request is active.
     */
    function syncInputControls(isLoading) {
      var hasValue = inputEl.value.length > 0;
      if (spinnerEl) spinnerEl.classList.toggle("d-none", !isLoading);
      if (clearEl) clearEl.classList.toggle("d-none", isLoading || !hasValue);
      if (toolbarEl) toolbarEl.classList.toggle("d-none", isLoading || hasValue);
    }

    /**
     * Displays the idle view containing recent searches and permission-filtered shortcuts.
     */
    function showMainView() {
      syncInputControls(false);
      wrapperEl.classList.remove("d-none");
      if (prefsFormEl) prefsFormEl.classList.add("d-none");
      resultsEl.classList.add("d-none");
      emptyEl.classList.add("d-none");
      mainEl.classList.remove("d-none");
    }

    /**
     * Displays grouped search results returned by the server.
     *
     * @param {Array} groups Non-empty category groups from the JSON response.
     */
    function showResultsView(groups) {
      syncInputControls(false);
      wrapperEl.classList.remove("d-none");
      if (prefsFormEl) prefsFormEl.classList.add("d-none");
      mainEl.classList.add("d-none");
      emptyEl.classList.add("d-none");
      renderResults(groups);
      resultsEl.classList.remove("d-none");
    }

    /**
     * Displays the empty-results panel when no records match the query.
     */
    function showEmptyView() {
      syncInputControls(false);
      wrapperEl.classList.remove("d-none");
      if (prefsFormEl) prefsFormEl.classList.add("d-none");
      mainEl.classList.add("d-none");
      resultsEl.classList.add("d-none");
      emptyEl.classList.remove("d-none");
    }

    /**
     * Switches the dropdown body to the scope preferences panel.
     */
    function showPreferencesView() {
      if (!prefsFormEl) return;
      syncScopeCheckboxes();
      wrapperEl.classList.add("d-none");
      prefsFormEl.classList.remove("d-none");
    }

    /**
     * Exits the scope preferences panel and returns to the active search content.
     */
    function hidePreferencesView() {
      if (!prefsFormEl) return;
      prefsFormEl.classList.add("d-none");
      wrapperEl.classList.remove("d-none");
      inputEl.focus();
    }
    //#endregion

    //#region DOM rendering
    /**
     * Renders clickable recent query pills into `#adminSearchRecentList`.
     */
    function renderRecentQueries() {
      if (!recentSectionEl || !recentListEl) return;

      var queries = loadRecentQueries();
      recentListEl.innerHTML = "";

      if (!queries.length) {
        recentSectionEl.classList.add("d-none");
        return;
      }

      recentSectionEl.classList.remove("d-none");
      queries.forEach(function (q) {
        var group = document.createElement("div");
        group.className = "btn-group btn-group-sm";
        group.setAttribute("role", "group");

        var pickBtn = document.createElement("button");
        pickBtn.type = "button";
        pickBtn.className = "btn btn-light btn-active-light-primary fs-7 py-1 px-3";
        pickBtn.textContent = q;
        pickBtn.addEventListener("click", function () {
          inputEl.value = q;
          executeSearch(q);
          inputEl.focus();
        });

        var removeBtn = document.createElement("button");
        removeBtn.type = "button";
        removeBtn.className = "btn btn-light btn-active-light-danger fs-7 py-1 px-2";
        removeBtn.setAttribute("title", "حذف از تاریخچه");
        removeBtn.textContent = "×";
        removeBtn.addEventListener("click", function (e) {
          e.stopPropagation();
          removeRecentQuery(q);
        });

        group.appendChild(pickBtn);
        group.appendChild(removeBtn);
        recentListEl.appendChild(group);
      });
    }

    /**
     * Builds the icon or thumbnail symbol container for a single search result row.
     *
     * @param {string|null|undefined} imageUrl Optional public image URL.
     * @param {string} title Alt text fallback for thumbnail images.
     * @param {string} iconClass Metronic KeenIcon class name.
     * @returns {HTMLElement} Constructed symbol wrapper element.
     */
    function buildItemSymbol(imageUrl, title, iconClass) {
      var symbol = document.createElement("div");
      symbol.className = "symbol symbol-40px me-4 flex-shrink-0";

      var renderIconFallback = function () {
        symbol.innerHTML = "";
        var label = document.createElement("span");
        label.className = "symbol-label bg-light";
        var icon = document.createElement("i");
        icon.className = "ki-duotone " + (iconClass || "ki-magnifier") + " fs-2 text-primary";
        for (var p = 1; p <= 4; p++) {
          var pathSpan = document.createElement("span");
          pathSpan.className = "path" + p;
          icon.appendChild(pathSpan);
        }
        label.appendChild(icon);
        symbol.appendChild(label);
      };

      if (imageUrl) {
        var img = document.createElement("img");
        img.src = imageUrl;
        img.alt = title || "";
        img.className = "object-fit-cover rounded";
        img.addEventListener("error", renderIconFallback, { once: true });
        symbol.appendChild(img);
      } else {
        renderIconFallback();
      }

      return symbol;
    }

    /**
     * Populates `#adminSearchResultsList` with grouped navigation links built safely via DOM APIs.
     *
     * @param {Array} groups Result groups returned from the backend endpoint.
     */
    function renderResults(groups) {
      resultsListEl.innerHTML = "";

      groups.forEach(function (group, groupIndex) {
        var categoryTitle = group.categoryTitle || group.CategoryTitle || "";
        var items = group.items || group.Items || [];
        if (!items.length) return;

        var heading = document.createElement("h3");
        heading.className = "fs-7 fw-bold text-muted m-0 " + (groupIndex > 0 ? "pt-4 " : "") + "pb-3";
        heading.textContent = categoryTitle + " (" + items.length + ")";
        resultsListEl.appendChild(heading);

        items.forEach(function (item) {
          var url = item.url || item.Url || "#";
          var title = item.title || item.Title || "";
          var subtitle = item.subtitle || item.Subtitle || "";
          var imageUrl = item.imageUrl || item.ImageUrl || "";
          var iconClass = item.iconClass || item.IconClass || "ki-magnifier";

          var link = document.createElement("a");
          link.href = url;
          link.className = "d-flex text-gray-900 text-hover-primary align-items-center mb-2 rounded p-2 bg-hover-light";
          link.addEventListener("click", function () {
            addRecentQuery(lastExecutedQuery || inputEl.value);
          });

          link.appendChild(buildItemSymbol(imageUrl, title, iconClass));

          var textWrap = document.createElement("div");
          textWrap.className = "d-flex flex-column justify-content-start fw-semibold overflow-hidden";

          var titleSpan = document.createElement("span");
          titleSpan.className = "fs-6 fw-semibold text-truncate";
          titleSpan.textContent = title;

          var subtitleSpan = document.createElement("span");
          subtitleSpan.className = "fs-7 fw-semibold text-muted text-truncate";
          subtitleSpan.textContent = subtitle;

          textWrap.appendChild(titleSpan);
          textWrap.appendChild(subtitleSpan);
          link.appendChild(textWrap);
          resultsListEl.appendChild(link);
        });
      });
    }
    //#endregion

    //#region Search execution
    /**
     * Cancels any active fetch request and pending debounce timer.
     */
    function cancelPendingSearch() {
      if (debounceTimer !== null) {
        window.clearTimeout(debounceTimer);
        debounceTimer = null;
      }
      if (activeAbortController) {
        activeAbortController.abort();
        activeAbortController = null;
      }
    }

    /**
     * Executes the live search GET call against the Admin home global search handler.
     *
     * @param {string} rawQuery Raw query text entered by the staff member.
     */
    function executeSearch(rawQuery) {
      var trimmed = (rawQuery || "").trim();
      if (trimmed.length < MIN_QUERY_LENGTH) {
        cancelPendingSearch();
        showMainView();
        return;
      }

      if (!enabledScopes.length) {
        showEmptyView();
        return;
      }

      if (activeAbortController) {
        activeAbortController.abort();
      }

      var seq = ++requestSequence;
      lastExecutedQuery = trimmed;
      activeAbortController = typeof window.AbortController !== "undefined"
        ? new window.AbortController()
        : null;

      syncInputControls(true);

      var separator = searchUrl.indexOf("?") === -1 ? "?" : "&";
      var endpoint = searchUrl +
        separator +
        "q=" + encodeURIComponent(trimmed) +
        "&categories=" + encodeURIComponent(enabledScopes.join(","));

      var fetchOptions = {
        method: "GET",
        credentials: "same-origin",
        headers: {
          "Accept": "application/json",
          "X-Requested-With": "XMLHttpRequest"
        }
      };
      if (activeAbortController) {
        fetchOptions.signal = activeAbortController.signal;
      }

      window.fetch(endpoint, fetchOptions)
        .then(function (response) {
          if (!response.ok) {
            throw new Error("Search request failed with status " + response.status);
          }
          return response.json();
        })
        .then(function (payload) {
          if (seq !== requestSequence) return;
          activeAbortController = null;

          var data = payload && (payload.data || payload.Data);
          var groups = data && (data.groups || data.Groups);
          if (!Array.isArray(groups) || !groups.length) {
            showEmptyView();
            return;
          }

          showResultsView(groups);
        })
        .catch(function (err) {
          if (err && err.name === "AbortError") return;
          if (seq !== requestSequence) return;
          activeAbortController = null;
          showEmptyView();
        });
    }

    /**
     * Schedules a debounced search after user input stops briefly.
     */
    function scheduleSearch() {
      var trimmed = (inputEl.value || "").trim();
      if (trimmed.length < MIN_QUERY_LENGTH) {
        cancelPendingSearch();
        showMainView();
        return;
      }

      syncInputControls(false);
      if (debounceTimer !== null) {
        window.clearTimeout(debounceTimer);
      }

      debounceTimer = window.setTimeout(function () {
        debounceTimer = null;
        executeSearch(inputEl.value);
      }, DEBOUNCE_DELAY_MS);
    }

    /**
     * Clears the search input, aborts pending searches, and restores the idle panel.
     */
    function resetSearchInput() {
      cancelPendingSearch();
      requestSequence++;
      lastExecutedQuery = "";
      inputEl.value = "";
      showMainView();
      inputEl.focus();
    }
    //#endregion

    //#region Event wiring
    if (menuObject) {
      menuObject.on("kt.menu.dropdown.show", function () {
        if (toggleEl) toggleEl.classList.add("active", "show");
      });
      menuObject.on("kt.menu.dropdown.hide", function () {
        if (toggleEl) toggleEl.classList.remove("active", "show");
      });
      menuObject.on("kt.menu.dropdown.shown", function () {
        inputEl.focus();
      });
    }

    if (toggleEl) {
      toggleEl.addEventListener("click", function (e) {
        e.preventDefault();
        e.stopPropagation();
        if (isDropdownOpen()) {
          closeDropdown();
        } else {
          openDropdown();
        }
      });
    }

    if (formEl) {
      formEl.addEventListener("submit", function (e) {
        e.preventDefault();
        if (debounceTimer !== null) {
          window.clearTimeout(debounceTimer);
          debounceTimer = null;
        }
        executeSearch(inputEl.value);
      });
    }

    inputEl.addEventListener("input", scheduleSearch);

    inputEl.addEventListener("keydown", function (e) {
      if (e.key === "Escape") {
        e.preventDefault();
        closeDropdown();
      }
    });

    if (clearEl) {
      clearEl.addEventListener("click", function (e) {
        e.preventDefault();
        resetSearchInput();
      });
    }

    if (clearHistoryBtn) {
      clearHistoryBtn.addEventListener("click", function (e) {
        e.preventDefault();
        clearRecentQueries();
      });
    }

    if (prefsShowEl && prefsFormEl) {
      prefsShowEl.addEventListener("click", function (e) {
        e.preventDefault();
        showPreferencesView();
      });
    }

    if (prefsDismissEl && prefsFormEl) {
      prefsDismissEl.addEventListener("click", function (e) {
        e.preventDefault();
        syncScopeCheckboxes();
        hidePreferencesView();
      });
    }

    if (prefsFormEl) {
      prefsFormEl.addEventListener("submit", function (e) {
        e.preventDefault();
        var nextScopes = scopeCheckboxes
          .filter(function (cb) { return cb.checked; })
          .map(function (cb) { return cb.getAttribute("data-admin-search-scope"); })
          .filter(Boolean);

        // Keep at least one active scope so saving doesn't silently disable all search results.
        if (!nextScopes.length) {
          nextScopes = availableScopes.slice();
        }

        enabledScopes = nextScopes;
        saveEnabledScopes(enabledScopes);
        syncScopeCheckboxes();
        hidePreferencesView();

        if ((inputEl.value || "").trim().length >= MIN_QUERY_LENGTH) {
          executeSearch(inputEl.value);
        }
      });
    }

    // Open header global search quickly with Ctrl+K (or Cmd+K) when not focused inside an editor.
    document.addEventListener("keydown", function (e) {
      if ((e.ctrlKey || e.metaKey) && !e.shiftKey && !e.altKey && (e.key === "k" || e.key === "K")) {
        e.preventDefault();
        openDropdown();
      }
    });

    syncScopeCheckboxes();
    renderRecentQueries();
    showMainView();
    //#endregion
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", initAdminGlobalSearch);
  } else {
    initAdminGlobalSearch();
  }
})(window, document);
