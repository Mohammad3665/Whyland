/* ============================================================
 * public-search.js — live autocomplete search for the public site
 * Dependencies: Tailwind CSS styles, rendered triggers `[data-public-autocomplete]`
 *               and optional header modal `#public-header-search-modal`.
 *
 * Powers both:
 * 1) Header global search modal (`scope="all"` -> courses + blog posts)
 * 2) Inline search dropdowns on `/courses` (`scope="courses"`) and `/blog` (`scope="blogs"`)
 * ============================================================ */
(function (window, document) {
  "use strict";

  //#region Constants
  var RECENT_STORAGE_KEY = "whyland_public_search_recent";
  var MAX_RECENT_QUERIES = 5;
  var MIN_QUERY_LENGTH = 2;
  var DEBOUNCE_DELAY_MS = 240;
  var MAX_CACHE_ENTRIES = 30;
  var SVG_NS = "http://www.w3.org/2000/svg";

  var CLS = {
    dropdown: "absolute top-[calc(100%+0.5rem)] end-0 z-[60] max-h-[26rem] w-[min(23rem,calc(100vw-2rem))] overflow-y-auto rounded-2xl border border-border bg-white p-2 shadow-[0_20px_45px_rgba(17,17,17,0.14)] animate-rise-up-sm motion-reduce:animate-none max-sm:start-0 max-sm:w-full hidden",
    section: "mb-3 last:mb-0",
    sectionHead: "flex items-center justify-between px-2 py-1.5",
    sectionTitle: "text-xs font-bold text-body",
    sectionAll: "text-xs font-semibold text-primary hover:underline",
    message: "px-3 py-5 text-center text-[0.8125rem] leading-7 text-body",
    footer: "mt-2 flex flex-wrap gap-2 border-t border-border pt-2",
    footerBtn: "inline-flex flex-1 cursor-pointer items-center justify-center rounded-xl border border-border bg-light px-3 py-2 text-xs font-semibold text-dark transition-colors duration-150 hover:border-primary hover:bg-[#fff6f2] hover:text-primary",
    recent: "flex flex-col gap-2.5 px-1 pt-1 pb-2",
    recentHead: "flex items-center justify-between text-xs font-bold text-body",
    recentClear: "cursor-pointer border-0 bg-transparent text-[0.72rem] text-body hover:text-primary",
    recentPills: "flex flex-wrap gap-1.5",
    recentPill: "cursor-pointer rounded-full border border-border bg-light px-3 py-1 text-xs text-dark transition-colors duration-150 hover:border-primary hover:text-primary",
    thumb: "flex size-11 shrink-0 items-center justify-center overflow-hidden rounded-[0.625rem] border border-border bg-light text-primary",
    item: "public-search-item flex items-center gap-3 rounded-xl border border-transparent p-2 text-inherit no-underline transition-colors duration-150 hover:border-primary/25 hover:bg-[#fff6f2] aria-[selected=true]:border-primary/25 aria-[selected=true]:bg-[#fff6f2]",
    content: "min-w-0 flex-1",
    title: "truncate text-sm font-semibold text-dark",
    meta: "mt-0.5 flex items-center justify-between gap-2 text-xs text-body",
    subtitle: "min-w-0 truncate",
    badgePrice: "shrink-0 text-[0.72rem] font-semibold text-primary",
    badgeFree: "shrink-0 text-[0.72rem] font-semibold text-green-600",
    badgeDate: "shrink-0 text-[0.72rem] font-semibold text-body",
  };
  //#endregion

  //#region Shared cache and storage helpers
  var responseCache = new window.Map();

  /**
   * Stores a server response in a small FIFO in-memory cache so re-focusing or backspacing
   * avoids duplicate HTTP requests during the current page visit.
   *
   * @param {string} cacheKey Composite key formatted as `scope:query`.
   * @param {object} payload Response payload returned by `/search/autocomplete`.
   */
  function rememberCachedResult(cacheKey, payload) {
    if (responseCache.size >= MAX_CACHE_ENTRIES) {
      var oldestKey = responseCache.keys().next().value;
      responseCache.delete(oldestKey);
    }
    responseCache.set(cacheKey, payload);
  }

  /**
   * Reads saved recent search keywords from `localStorage`.
   *
   * @returns {string[]} Recent trimmed queries starting with the latest.
   */
  function loadRecentQueries() {
    try {
      var raw = window.localStorage.getItem(RECENT_STORAGE_KEY);
      if (!raw) return [];
      var parsed = JSON.parse(raw);
      if (!Array.isArray(parsed)) return [];
      return parsed.filter(function (entry) {
        return typeof entry === "string" && entry.trim().length >= MIN_QUERY_LENGTH;
      });
    } catch (e) {
      return [];
    }
  }

  /**
   * Persists a query into `localStorage` for display inside the global search modal.
   *
   * @param {string} query Search text to store.
   */
  function addRecentQuery(query) {
    var trimmed = (query || "").trim();
    if (trimmed.length < MIN_QUERY_LENGTH) return;

    var updated = loadRecentQueries().filter(function (item) {
      return item.toLowerCase() !== trimmed.toLowerCase();
    });
    updated.unshift(trimmed);
    if (updated.length > MAX_RECENT_QUERIES) {
      updated = updated.slice(0, MAX_RECENT_QUERIES);
    }

    try {
      window.localStorage.setItem(RECENT_STORAGE_KEY, JSON.stringify(updated));
    } catch (e) {
      // Ignore storage quota or private-browsing blocks.
    }
  }

  /**
   * Clears all saved recent queries from `localStorage`.
   */
  function clearRecentQueries() {
    try {
      window.localStorage.removeItem(RECENT_STORAGE_KEY);
    } catch (e) {
      // Ignore storage failures cleanly.
    }
  }
  //#endregion

  //#region Shared DOM builders
  /**
   * Creates an inline fallback SVG icon representing a course or blog post when no thumbnail is present.
   *
   * @param {"course"|"blog"} kind Entity type used to select the icon glyph.
   * @returns {SVGElement} Clean inline SVG element.
   */
  function createFallbackSvg(kind) {
    var svg = document.createElementNS(SVG_NS, "svg");
    svg.setAttribute("viewBox", "0 0 24 24");
    svg.setAttribute("fill", "none");
    svg.setAttribute("stroke", "currentColor");
    svg.setAttribute("stroke-width", "1.8");
    svg.setAttribute("class", "size-5");
    svg.setAttribute("aria-hidden", "true");

    if (kind === "course") {
      var path1 = document.createElementNS(SVG_NS, "path");
      path1.setAttribute("d", "M12 6.253v13m0-13C10.832 5.477 9.246 5 7.5 5S4.168 5.477 3 6.253v13C4.168 18.477 5.754 18 7.5 18s3.332.477 4.5 1.253m0-13C13.168 5.477 14.754 5 16.5 5c1.747 0 3.332.477 4.5 1.253v13C19.832 18.477 18.247 18 16.5 18c-1.746 0-3.332.477-4.5 1.253");
      svg.appendChild(path1);
    } else {
      var path2 = document.createElementNS(SVG_NS, "path");
      path2.setAttribute("d", "M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z");
      var polyline = document.createElementNS(SVG_NS, "polyline");
      polyline.setAttribute("points", "14 2 14 8 20 8");
      var line1 = document.createElementNS(SVG_NS, "line");
      line1.setAttribute("x1", "8");
      line1.setAttribute("y1", "13");
      line1.setAttribute("x2", "16");
      line1.setAttribute("y2", "13");
      svg.appendChild(path2);
      svg.appendChild(polyline);
      svg.appendChild(line1);
    }

    return svg;
  }

  /**
   * Builds a thumbnail container with image error fallback so broken thumbnails degrade gracefully.
   *
   * @param {string|null|undefined} imageUrl Optional public thumbnail URL.
   * @param {string} altText Image alternative text.
   * @param {"course"|"blog"} kind Entity type selecting the fallback glyph.
   * @returns {HTMLElement} Constructed thumbnail wrapper.
   */
  function buildThumbnail(imageUrl, altText, kind) {
    var box = document.createElement("div");
    box.className = CLS.thumb;

    var renderFallback = function () {
      box.innerHTML = "";
      box.appendChild(createFallbackSvg(kind));
    };

    if (imageUrl) {
      var img = document.createElement("img");
      img.src = imageUrl;
      img.alt = altText || "";
      img.className = "size-full object-cover";
      img.loading = "lazy";
      img.addEventListener("error", renderFallback, { once: true });
      box.appendChild(img);
    } else {
      renderFallback();
    }

    return box;
  }

  /**
   * Builds a clickable suggestion row targeting a public course detail page.
   *
   * @param {object} course Hydrated course DTO returned from `/search/autocomplete`.
   * @param {Function} onPick Callback executed when the user clicks the row.
   * @returns {HTMLAnchorElement} Anchor element representing the suggestion.
   */
  function buildCourseItem(course, onPick) {
    var name = course.name || course.Name || "";
    var url = course.url || course.Url || "#";
    var imageUrl = course.imageUrl || course.ImageUrl || "";
    var instructors = course.instructorNames || course.InstructorNames || "";
    var categories = course.categoryNames || course.CategoryNames || "";
    var priceText = course.priceText || course.PriceText || "";
    var effectivePrice = course.effectivePrice !== undefined ? course.effectivePrice : course.EffectivePrice;

    var link = document.createElement("a");
    link.href = url;
    link.className = CLS.item;
    link.setAttribute("role", "option");
    link.addEventListener("click", function () {
      if (typeof onPick === "function") onPick();
    });

    link.appendChild(buildThumbnail(imageUrl, name, "course"));

    var content = document.createElement("div");
    content.className = CLS.content;

    var titleEl = document.createElement("div");
    titleEl.className = CLS.title;
    titleEl.textContent = name;

    var metaEl = document.createElement("div");
    metaEl.className = CLS.meta;

    var subEl = document.createElement("span");
    subEl.className = CLS.subtitle;
    subEl.textContent = instructors || categories || "دوره آموزشی";

    var badgeEl = document.createElement("span");
    var isFree = effectivePrice === null || effectivePrice === undefined || Number(effectivePrice) <= 0;
    badgeEl.className = isFree ? CLS.badgeFree : CLS.badgePrice;
    badgeEl.textContent = priceText || (isFree ? "رایگان" : "");

    metaEl.appendChild(subEl);
    metaEl.appendChild(badgeEl);
    content.appendChild(titleEl);
    content.appendChild(metaEl);
    link.appendChild(content);

    return link;
  }

  /**
   * Builds a clickable suggestion row targeting a public blog article page.
   *
   * @param {object} post Hydrated blog DTO returned from `/search/autocomplete`.
   * @param {Function} onPick Callback executed when the user clicks the row.
   * @returns {HTMLAnchorElement} Anchor element representing the suggestion.
   */
  function buildBlogItem(post, onPick) {
    var title = post.title || post.Title || "";
    var url = post.url || post.Url || "#";
    var imageUrl = post.imageUrl || post.ImageUrl || "";
    var categoryName = post.categoryName || post.CategoryName || "";
    var dateText = post.publishedDateText || post.PublishedDateText || "";

    var link = document.createElement("a");
    link.href = url;
    link.className = CLS.item;
    link.setAttribute("role", "option");
    link.addEventListener("click", function () {
      if (typeof onPick === "function") onPick();
    });

    link.appendChild(buildThumbnail(imageUrl, title, "blog"));

    var content = document.createElement("div");
    content.className = CLS.content;

    var titleEl = document.createElement("div");
    titleEl.className = CLS.title;
    titleEl.textContent = title;

    var metaEl = document.createElement("div");
    metaEl.className = CLS.meta;

    var subEl = document.createElement("span");
    subEl.className = CLS.subtitle;
    subEl.textContent = categoryName || "مقاله";

    var dateEl = document.createElement("span");
    dateEl.className = CLS.badgeDate;
    dateEl.textContent = dateText;

    metaEl.appendChild(subEl);
    metaEl.appendChild(dateEl);
    content.appendChild(titleEl);
    content.appendChild(metaEl);
    link.appendChild(content);

    return link;
  }

  /**
   * Fetches autocomplete results cleanly with abort support for superseded requests.
   *
   * @param {string} baseUrl Endpoint path (`/search/autocomplete`).
   * @param {string} query Trimmed search phrase.
   * @param {string} scope Target scope (`all`, `courses`, or `blogs`).
   * @param {AbortController|null} abortController Controller used to cancel prior requests.
   * @returns {Promise<object>} Normalized result object `{ courses, blogPosts }`.
   */
  function fetchAutocomplete(baseUrl, query, scope, abortController) {
    var cacheKey = scope + ":" + query.toLowerCase();
    if (responseCache.has(cacheKey)) {
      return Promise.resolve(responseCache.get(cacheKey));
    }

    var separator = baseUrl.indexOf("?") === -1 ? "?" : "&";
    var url = baseUrl + separator +
      "q=" + encodeURIComponent(query) +
      "&scope=" + encodeURIComponent(scope);

    var options = {
      method: "GET",
      credentials: "same-origin",
      headers: {
        "Accept": "application/json",
        "X-Requested-With": "XMLHttpRequest"
      }
    };
    if (abortController) {
      options.signal = abortController.signal;
    }

    return window.fetch(url, options)
      .then(function (response) {
        if (!response.ok) {
          throw new Error("Search HTTP " + response.status);
        }
        return response.json();
      })
      .then(function (payload) {
        var data = payload && (payload.data || payload.Data);
        var normalized = {
          query: query,
          courses: (data && (data.courses || data.Courses)) || [],
          blogPosts: (data && (data.blogPosts || data.BlogPosts)) || []
        };
        rememberCachedResult(cacheKey, normalized);
        return normalized;
      });
  }
  //#endregion

  //#region Keyboard selection helper
  /**
   * Updates `aria-selected` highlighting across rendered `.public-search-item` nodes.
   *
   * @param {HTMLElement} container Scrollable container holding suggestion anchors.
   * @param {number} index Active zero-based index (`-1` clears highlight).
   */
  function applyActiveHighlight(container, index) {
    var items = container.querySelectorAll(".public-search-item");
    items.forEach(function (el, i) {
      var active = i === index;
      el.setAttribute("aria-selected", active ? "true" : "false");
      if (active && typeof el.scrollIntoView === "function") {
        el.scrollIntoView({ block: "nearest" });
      }
    });
  }
  //#endregion

  //#region Inline catalog / blog autocomplete
  /**
   * Attaches live autocomplete dropdown behavior to an inline listing search input
   * inside `/courses` or `/blog`.
   *
   * @param {HTMLInputElement} inputEl Target search input element.
   */
  function bindInlineAutocomplete(inputEl) {
    var scope = inputEl.getAttribute("data-public-autocomplete");
    var baseUrl = inputEl.getAttribute("data-autocomplete-url");
    var wrapper = inputEl.parentElement;
    if (!scope || !baseUrl || !wrapper) return;

    var dropdown = document.createElement("div");
    dropdown.className = CLS.dropdown;
    dropdown.setAttribute("role", "listbox");
    wrapper.appendChild(dropdown);

    inputEl.setAttribute("role", "combobox");
    inputEl.setAttribute("aria-autocomplete", "list");
    inputEl.setAttribute("aria-expanded", "false");

    var debounceTimer = null;
    var activeAbortController = null;
    var requestSeq = 0;
    var activeIndex = -1;

    /** Opens the dropdown panel. */
    function openDropdown() {
      dropdown.classList.remove("hidden");
      inputEl.setAttribute("aria-expanded", "true");
    }

    /** Closes the dropdown panel and resets keyboard selection. */
    function closeDropdown() {
      dropdown.classList.add("hidden");
      inputEl.setAttribute("aria-expanded", "false");
      activeIndex = -1;
      applyActiveHighlight(dropdown, -1);
    }

    /**
     * Submits the enclosing GET filter form cleanly.
     */
    function submitEnclosingForm() {
      addRecentQuery(inputEl.value);
      closeDropdown();
      if (inputEl.form) {
        inputEl.form.submit();
      }
    }

    /**
     * Renders matched suggestions or empty state inside the inline dropdown.
     *
     * @param {string} query Trimmed keyword executed.
     * @param {object} data Normalized `{ courses, blogPosts }` payload.
     */
    function renderDropdown(query, data) {
      dropdown.innerHTML = "";
      activeIndex = -1;

      var items = scope === "courses" ? data.courses : data.blogPosts;
      var sectionLabel = scope === "courses" ? "دوره‌های پیشنهادی" : "مقالات پیشنهادی";

      if (items.length) {
        var section = document.createElement("div");
        section.className = CLS.section;

        var head = document.createElement("div");
        head.className = CLS.sectionHead;

        var title = document.createElement("span");
        title.className = CLS.sectionTitle;
        title.textContent = sectionLabel;

        head.appendChild(title);
        section.appendChild(head);

        items.forEach(function (entry) {
          var rowEl = scope === "courses"
            ? buildCourseItem(entry, function () { addRecentQuery(query); })
            : buildBlogItem(entry, function () { addRecentQuery(query); });
          section.appendChild(rowEl);
        });

        dropdown.appendChild(section);
      } else {
        var emptyEl = document.createElement("div");
        emptyEl.className = CLS.message;
        emptyEl.textContent = "موردی برای «" + query + "» یافت نشد.";
        dropdown.appendChild(emptyEl);
      }

      var footer = document.createElement("div");
      footer.className = CLS.footer;

      var allBtn = document.createElement("button");
      allBtn.type = "button";
      allBtn.className = CLS.footerBtn;
      allBtn.textContent = "مشاهده همه نتایج برای «" + query + "»";
      allBtn.addEventListener("click", submitEnclosingForm);

      footer.appendChild(allBtn);
      dropdown.appendChild(footer);

      openDropdown();
    }

    /**
     * Executes debounced search for the current input value.
     *
     * @param {string} rawText Raw input value.
     */
    function runSearch(rawText) {
      var trimmed = (rawText || "").trim();
      if (trimmed.length < MIN_QUERY_LENGTH) {
        closeDropdown();
        return;
      }

      if (activeAbortController) {
        activeAbortController.abort();
      }
      var seq = ++requestSeq;
      activeAbortController = typeof window.AbortController !== "undefined"
        ? new window.AbortController()
        : null;

      fetchAutocomplete(baseUrl, trimmed, scope, activeAbortController)
        .then(function (data) {
          if (seq !== requestSeq) return;
          activeAbortController = null;
          renderDropdown(trimmed, data);
        })
        .catch(function (err) {
          if (err && err.name === "AbortError") return;
          if (seq !== requestSeq) return;
          activeAbortController = null;
        });
    }

    inputEl.addEventListener("input", function () {
      var trimmed = (inputEl.value || "").trim();
      if (debounceTimer !== null) {
        window.clearTimeout(debounceTimer);
        debounceTimer = null;
      }

      if (trimmed.length < MIN_QUERY_LENGTH) {
        if (activeAbortController) {
          activeAbortController.abort();
          activeAbortController = null;
        }
        requestSeq++;
        closeDropdown();
        return;
      }

      debounceTimer = window.setTimeout(function () {
        debounceTimer = null;
        runSearch(inputEl.value);
      }, DEBOUNCE_DELAY_MS);
    });

    inputEl.addEventListener("focus", function () {
      if ((inputEl.value || "").trim().length >= MIN_QUERY_LENGTH) {
        runSearch(inputEl.value);
      }
    });

    inputEl.addEventListener("keydown", function (e) {
      if (dropdown.classList.contains("hidden")) return;

      var rows = dropdown.querySelectorAll(".public-search-item");
      if (e.key === "ArrowDown") {
        if (!rows.length) return;
        e.preventDefault();
        activeIndex = (activeIndex + 1) % rows.length;
        applyActiveHighlight(dropdown, activeIndex);
      } else if (e.key === "ArrowUp") {
        if (!rows.length) return;
        e.preventDefault();
        activeIndex = activeIndex <= 0 ? rows.length - 1 : activeIndex - 1;
        applyActiveHighlight(dropdown, activeIndex);
      } else if (e.key === "Enter") {
        if (activeIndex >= 0 && rows[activeIndex]) {
          e.preventDefault();
          addRecentQuery(inputEl.value);
          window.location.href = rows[activeIndex].href;
        } else {
          addRecentQuery(inputEl.value);
          closeDropdown();
        }
      } else if (e.key === "Escape") {
        e.preventDefault();
        closeDropdown();
      }
    });

    document.addEventListener("click", function (e) {
      if (!wrapper.contains(e.target)) {
        closeDropdown();
      }
    });
  }
  //#endregion

  //#region Header global search modal
  /**
   * Initializes the global site header search modal (`#public-header-search-modal`)
   * searching published courses and blog posts together.
   */
  function bindHeaderSearchModal() {
    var modalEl = document.getElementById("public-header-search-modal");
    var openBtn = document.getElementById("public-header-search-open");
    var inputEl = document.getElementById("public-header-search-input");
    var bodyEl = document.getElementById("public-header-search-body");
    var spinnerEl = document.getElementById("public-header-search-spinner");
    var clearBtn = document.getElementById("public-header-search-clear");

    if (!modalEl || !openBtn || !inputEl || !bodyEl) return;

    var baseUrl = inputEl.getAttribute("data-autocomplete-url") || "/search/autocomplete";
    var coursesUrl = inputEl.getAttribute("data-courses-url") || "/courses";
    var blogsUrl = inputEl.getAttribute("data-blogs-url") || "/blog";

    var debounceTimer = null;
    var activeAbortController = null;
    var requestSeq = 0;
    var activeIndex = -1;
    var previousOverflow = "";

    /**
     * Builds a clean listing URL carrying a `?search=` query parameter.
     *
     * @param {string} rootUrl Base route (`/courses` or `/blog`).
     * @param {string} query Search text to forward.
     * @returns {string} Navigable search listing URL.
     */
    function buildListingSearchUrl(rootUrl, query) {
      var trimmed = (query || "").trim();
      if (!trimmed) return rootUrl;
      var separator = rootUrl.indexOf("?") === -1 ? "?" : "&";
      return rootUrl + separator + "search=" + encodeURIComponent(trimmed);
    }

    /**
     * Toggles clear button and loading spinner visibility around the modal input.
     *
     * @param {boolean} isLoading True while `/search/autocomplete` request is running.
     */
    function syncHeaderControls(isLoading) {
      var hasValue = inputEl.value.length > 0;
      if (spinnerEl) {
        spinnerEl.classList.toggle("hidden", !isLoading);
        spinnerEl.classList.toggle("inline-block", isLoading);
      }
      if (clearBtn) {
        var showClear = !isLoading && hasValue;
        clearBtn.classList.toggle("hidden", !showClear);
        clearBtn.classList.toggle("inline-flex", showClear);
      }
    }

    /**
     * Renders the initial idle view containing saved recent queries and quick catalog links.
     */
    function renderIdleState() {
      bodyEl.innerHTML = "";
      activeIndex = -1;
      syncHeaderControls(false);

      var recent = loadRecentQueries();
      if (recent.length) {
        var recentWrap = document.createElement("div");
        recentWrap.className = CLS.recent;

        var head = document.createElement("div");
        head.className = CLS.recentHead;

        var headLabel = document.createElement("span");
        headLabel.textContent = "جستجوهای اخیر";

        var clearRecentBtn = document.createElement("button");
        clearRecentBtn.type = "button";
        clearRecentBtn.className = CLS.recentClear;
        clearRecentBtn.textContent = "پاک کردن";
        clearRecentBtn.addEventListener("click", function () {
          clearRecentQueries();
          renderIdleState();
        });

        head.appendChild(headLabel);
        head.appendChild(clearRecentBtn);

        var pills = document.createElement("div");
        pills.className = CLS.recentPills;
        recent.forEach(function (term) {
          var pill = document.createElement("button");
          pill.type = "button";
          pill.className = CLS.recentPill;
          pill.textContent = term;
          pill.addEventListener("click", function () {
            inputEl.value = term;
            executeModalSearch(term);
            inputEl.focus();
          });
          pills.appendChild(pill);
        });

        recentWrap.appendChild(head);
        recentWrap.appendChild(pills);
        bodyEl.appendChild(recentWrap);
      }

      var hint = document.createElement("div");
      hint.className = CLS.message;
      hint.textContent = "حداقل ۲ کاراکتر برای جستجو در دوره‌ها و مقالات تایپ کنید (مثلاً نام دوره، مدرس یا عنوان مقاله)";
      bodyEl.appendChild(hint);

      var footer = document.createElement("div");
      footer.className = CLS.footer;

      var coursesLink = document.createElement("a");
      coursesLink.href = coursesUrl;
      coursesLink.className = CLS.footerBtn;
      coursesLink.textContent = "مرور همه دوره‌ها";

      var blogsLink = document.createElement("a");
      blogsLink.href = blogsUrl;
      blogsLink.className = CLS.footerBtn;
      blogsLink.textContent = "مرور همه مقالات";

      footer.appendChild(coursesLink);
      footer.appendChild(blogsLink);
      bodyEl.appendChild(footer);
    }

    /**
     * Renders grouped course and blog suggestions inside the header modal.
     *
     * @param {string} query Trimmed keyword executed.
     * @param {object} data Normalized `{ courses, blogPosts }` payload.
     */
    function renderModalResults(query, data) {
      bodyEl.innerHTML = "";
      activeIndex = -1;
      syncHeaderControls(false);

      var hasCourses = data.courses.length > 0;
      var hasBlogs = data.blogPosts.length > 0;

      if (!hasCourses && !hasBlogs) {
        var emptyEl = document.createElement("div");
        emptyEl.className = CLS.message;
        emptyEl.textContent = "دوره یا مقاله‌ای با عبارت «" + query + "» یافت نشد.";
        bodyEl.appendChild(emptyEl);
      } else {
        if (hasCourses) {
          var courseSection = document.createElement("div");
          courseSection.className = CLS.section;

          var cHead = document.createElement("div");
          cHead.className = CLS.sectionHead;

          var cTitle = document.createElement("span");
          cTitle.className = CLS.sectionTitle;
          cTitle.textContent = "دوره‌ها (" + data.courses.length + ")";

          var cAll = document.createElement("a");
          cAll.href = buildListingSearchUrl(coursesUrl, query);
          cAll.className = CLS.sectionAll;
          cAll.textContent = "مشاهده در دوره‌ها";
          cAll.addEventListener("click", function () { addRecentQuery(query); });

          cHead.appendChild(cTitle);
          cHead.appendChild(cAll);
          courseSection.appendChild(cHead);

          data.courses.forEach(function (course) {
            courseSection.appendChild(buildCourseItem(course, function () { addRecentQuery(query); }));
          });

          bodyEl.appendChild(courseSection);
        }

        if (hasBlogs) {
          var blogSection = document.createElement("div");
          blogSection.className = CLS.section;

          var bHead = document.createElement("div");
          bHead.className = CLS.sectionHead;

          var bTitle = document.createElement("span");
          bTitle.className = CLS.sectionTitle;
          bTitle.textContent = "مقالات (" + data.blogPosts.length + ")";

          var bAll = document.createElement("a");
          bAll.href = buildListingSearchUrl(blogsUrl, query);
          bAll.className = CLS.sectionAll;
          bAll.textContent = "مشاهده در مقالات";
          bAll.addEventListener("click", function () { addRecentQuery(query); });

          bHead.appendChild(bTitle);
          bHead.appendChild(bAll);
          blogSection.appendChild(bHead);

          data.blogPosts.forEach(function (post) {
            blogSection.appendChild(buildBlogItem(post, function () { addRecentQuery(query); }));
          });

          bodyEl.appendChild(blogSection);
        }
      }

      var footer = document.createElement("div");
      footer.className = CLS.footer;

      var searchCoursesLink = document.createElement("a");
      searchCoursesLink.href = buildListingSearchUrl(coursesUrl, query);
      searchCoursesLink.className = CLS.footerBtn;
      searchCoursesLink.textContent = "جستجوی «" + query + "» در دوره‌ها";
      searchCoursesLink.addEventListener("click", function () { addRecentQuery(query); });

      var searchBlogsLink = document.createElement("a");
      searchBlogsLink.href = buildListingSearchUrl(blogsUrl, query);
      searchBlogsLink.className = CLS.footerBtn;
      searchBlogsLink.textContent = "جستجوی «" + query + "» در مقالات";
      searchBlogsLink.addEventListener("click", function () { addRecentQuery(query); });

      footer.appendChild(searchCoursesLink);
      footer.appendChild(searchBlogsLink);
      bodyEl.appendChild(footer);
    }

    /**
     * Sends an autocomplete request across both courses and blog posts for the modal.
     *
     * @param {string} rawQuery Raw keyword typed inside `#public-header-search-input`.
     */
    function executeModalSearch(rawQuery) {
      var trimmed = (rawQuery || "").trim();
      if (trimmed.length < MIN_QUERY_LENGTH) {
        if (activeAbortController) {
          activeAbortController.abort();
          activeAbortController = null;
        }
        requestSeq++;
        renderIdleState();
        return;
      }

      if (activeAbortController) {
        activeAbortController.abort();
      }
      var seq = ++requestSeq;
      activeAbortController = typeof window.AbortController !== "undefined"
        ? new window.AbortController()
        : null;

      syncHeaderControls(true);

      fetchAutocomplete(baseUrl, trimmed, "all", activeAbortController)
        .then(function (data) {
          if (seq !== requestSeq) return;
          activeAbortController = null;
          renderModalResults(trimmed, data);
        })
        .catch(function (err) {
          if (err && err.name === "AbortError") return;
          if (seq !== requestSeq) return;
          activeAbortController = null;
          renderModalResults(trimmed, { query: trimmed, courses: [], blogPosts: [] });
        });
    }

    /** Opens the global search modal and focuses the input. */
    function openModal() {
      if (!modalEl.classList.contains("hidden")) {
        inputEl.focus();
        return;
      }

      previousOverflow = document.body.style.overflow;
      document.body.style.overflow = "hidden";
      modalEl.removeAttribute("hidden");
      modalEl.classList.remove("hidden");

      if ((inputEl.value || "").trim().length >= MIN_QUERY_LENGTH) {
        executeModalSearch(inputEl.value);
      } else {
        renderIdleState();
      }

      window.setTimeout(function () {
        inputEl.focus();
      }, 30);
    }

    /** Closes the global search modal and restores background scroll state. */
    function closeModal() {
      if (modalEl.classList.contains("hidden")) return;

      if (debounceTimer !== null) {
        window.clearTimeout(debounceTimer);
        debounceTimer = null;
      }
      if (activeAbortController) {
        activeAbortController.abort();
        activeAbortController = null;
      }
      modalEl.classList.add("hidden");
      modalEl.setAttribute("hidden", "hidden");
      document.body.style.overflow = previousOverflow;
    }

    openBtn.addEventListener("click", openModal);

    modalEl.querySelectorAll("[data-public-search-close]").forEach(function (closeEl) {
      closeEl.addEventListener("click", closeModal);
    });

    if (clearBtn) {
      clearBtn.addEventListener("click", function () {
        inputEl.value = "";
        executeModalSearch("");
        inputEl.focus();
      });
    }

    inputEl.addEventListener("input", function () {
      var trimmed = (inputEl.value || "").trim();
      syncHeaderControls(false);

      if (debounceTimer !== null) {
        window.clearTimeout(debounceTimer);
        debounceTimer = null;
      }

      if (trimmed.length < MIN_QUERY_LENGTH) {
        executeModalSearch(trimmed);
        return;
      }

      debounceTimer = window.setTimeout(function () {
        debounceTimer = null;
        executeModalSearch(inputEl.value);
      }, DEBOUNCE_DELAY_MS);
    });

    inputEl.addEventListener("keydown", function (e) {
      var rows = bodyEl.querySelectorAll(".public-search-item");
      if (e.key === "ArrowDown") {
        if (!rows.length) return;
        e.preventDefault();
        activeIndex = (activeIndex + 1) % rows.length;
        applyActiveHighlight(bodyEl, activeIndex);
      } else if (e.key === "ArrowUp") {
        if (!rows.length) return;
        e.preventDefault();
        activeIndex = activeIndex <= 0 ? rows.length - 1 : activeIndex - 1;
        applyActiveHighlight(bodyEl, activeIndex);
      } else if (e.key === "Enter") {
        if (activeIndex >= 0 && rows[activeIndex]) {
          e.preventDefault();
          addRecentQuery(inputEl.value);
          window.location.href = rows[activeIndex].href;
        } else {
          var trimmed = (inputEl.value || "").trim();
          if (trimmed.length >= MIN_QUERY_LENGTH) {
            e.preventDefault();
            addRecentQuery(trimmed);
            var preferBlogs = window.location.pathname.toLowerCase().indexOf("/blog") === 0;
            window.location.href = buildListingSearchUrl(preferBlogs ? blogsUrl : coursesUrl, trimmed);
          }
        }
      } else if (e.key === "Escape") {
        e.preventDefault();
        closeModal();
      }
    });

    // Global keyboard shortcuts: Ctrl+K / Cmd+K or "/" outside editable fields.
    document.addEventListener("keydown", function (e) {
      if ((e.ctrlKey || e.metaKey) && !e.shiftKey && !e.altKey && (e.key === "k" || e.key === "K")) {
        e.preventDefault();
        openModal();
        return;
      }

      if (e.key === "Escape" && !modalEl.classList.contains("hidden")) {
        closeModal();
        return;
      }

      if (e.key === "/" && !e.ctrlKey && !e.metaKey && !e.altKey) {
        var tag = e.target && e.target.tagName ? e.target.tagName.toUpperCase() : "";
        var editable = e.target && (e.target.isContentEditable || tag === "INPUT" || tag === "TEXTAREA" || tag === "SELECT");
        if (!editable) {
          e.preventDefault();
          openModal();
        }
      }
    });
  }
  //#endregion

  //#region Bootstrap
  /**
   * Initializes both the site-wide header search modal and any inline listing autocomplete inputs.
   */
  function initPublicAutocomplete() {
    bindHeaderSearchModal();

    document.querySelectorAll("input[data-public-autocomplete]").forEach(function (inputEl) {
      if (inputEl.id === "public-header-search-input") return;
      bindInlineAutocomplete(inputEl);
    });
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", initPublicAutocomplete);
  } else {
    initPublicAutocomplete();
  }
  //#endregion
})(window, document);
