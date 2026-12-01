//#region Site Settings Pages Scripts
/**
 * Shared script for all Admin «تنظیمات سایت» pages (sections 12.1 / 12.2):
 *
 *   /SiteSettings/General/Index   تنظیمات عمومی
 *   /SiteSettings/Home/Index      تنظیمات صفحه اصلی
 *   /SiteSettings/Seo/Index       تنظیمات سئو
 *   /SiteSettings/Contact/Index   اطلاعات تماس
 *
 * Every page first renders persisted values read-only inside #kt_settings_page
 * (12.1); editing opens a single modal (12.2) via openSettingsModal() and saves
 * text values alongside uploaded or cleared images through multipart POST to
 * ?handler=SaveGroup via saveSettings().
 */

//#region Group Configuration
/**
 * Per-group field descriptors keyed by the `[data-settings-group]` attribute.
 * `key` identifies View_* and Form_* elements; `settingKey` matches `SiteSettingKeys`.
 */
var SETTINGS_GROUPS = {
  general: {
    saved: "تنظیمات عمومی با موفقیت ذخیره شد.",
    fields: [
      { key: "SiteTitle", settingKey: "site.title", label: "عنوان سایت", required: true },
      { key: "CopyrightText", settingKey: "site.copyright_text", label: "متن کپی‌رایت فوتر" },
      { key: "SiteDescription", settingKey: "site.description", label: "توضیحات سایت" },
      {
        key: "LogoDark",
        settingKey: "site.logo_dark",
        label: "لوگو (تم روشن)",
        type: "image",
        defaultSrc: "/public/assets/images/logo.png",
      },
      {
        key: "LogoLight",
        settingKey: "site.logo_light",
        label: "لوگو (تم تیره)",
        type: "image",
        defaultSrc: "/admin/assets/media/logos/logo-light.png",
      },
      {
        key: "Favicon",
        settingKey: "site.favicon",
        label: "فاوآیکون",
        type: "image",
        defaultSrc: "/public/assets/images/fav-icon.png",
      },
    ],
  },
  seo: {
    saved: "تنظیمات سئو با موفقیت ذخیره شد.",
    fields: [
      { key: "MetaTitle", settingKey: "seo.meta_title", label: "عنوان متا پیش‌فرض", required: true },
      { key: "MetaDescription", settingKey: "seo.meta_description", label: "توضیحات متا پیش‌فرض" },
      { key: "MetaKeywords", settingKey: "seo.meta_keywords", label: "کلمات کلیدی پیش‌فرض" },
      { key: "OgImage", settingKey: "seo.og_image", label: "تصویر Open Graph", type: "image" },
    ],
  },
  contact: {
    saved: "اطلاعات تماس با موفقیت ذخیره شد.",
    fields: [
      { key: "ContactIntro", settingKey: "contact.intro", label: "متن معرفی صفحه تماس" },
      { key: "Phone", settingKey: "contact.phone", label: "تلفن پشتیبانی", required: true, validate: isPhone },
      { key: "SupportHours", settingKey: "contact.support_hours", label: "ساعات کاری پاسخگویی" },
      { key: "Email", settingKey: "contact.email", label: "ایمیل پشتیبانی", required: true, validate: isEmail },
      { key: "EmailResponseTime", settingKey: "contact.email_response_time", label: "زمان پاسخگویی ایمیل" },
      { key: "Address", settingKey: "contact.address", label: "آدرس" },
      { key: "MapEmbedUrl", settingKey: "contact.map_embed_url", label: "لینک Embed نقشه", validate: isHttpUrl },
      { key: "SocialTelegram", settingKey: "contact.social_telegram", label: "تلگرام", validate: isHttpUrl },
      { key: "SocialInstagram", settingKey: "contact.social_instagram", label: "اینستاگرام", validate: isHttpUrl },
      { key: "SocialLinkedIn", settingKey: "contact.social_linkedin", label: "لینکدین", validate: isHttpUrl },
      { key: "SocialYouTube", settingKey: "contact.social_youtube", label: "یوتیوب / آپارات", validate: isHttpUrl },
    ],
  },
  home: {
    saved: "تنظیمات صفحه اصلی با موفقیت ذخیره شد.",
    fields: [
      { key: "HeroEyebrow", settingKey: "home.hero_eyebrow", label: "عبارت بالای تیتر" },
      { key: "HeroCtaText", settingKey: "home.hero_cta_text", label: "متن دکمه فراخوان" },
      { key: "HeroTitle", settingKey: "home.hero_title", label: "تیتر اصلی", required: true },
      { key: "HeroSubtitle", settingKey: "home.hero_subtitle", label: "توضیحات زیر تیتر" },
      { key: "FeaturedCoursesTitle", settingKey: "home.featured_courses_title", label: "عنوان دوره‌های ویژه" },
      { key: "FeaturedCoursesSubtitle", settingKey: "home.featured_courses_subtitle", label: "زیرعنوان دوره‌های ویژه" },
      { key: "LmsTitle", settingKey: "home.lms_title", label: "عنوان بخش LMS" },
      { key: "LmsCtaText", settingKey: "home.lms_cta_text", label: "متن دکمه LMS" },
      { key: "LmsDescription", settingKey: "home.lms_description", label: "توضیحات بخش LMS" },
      { key: "LmsFeature1", settingKey: "home.lms_feature_1", label: "ویژگی اول" },
      { key: "LmsFeature2", settingKey: "home.lms_feature_2", label: "ویژگی دوم" },
      { key: "LmsFeature3", settingKey: "home.lms_feature_3", label: "ویژگی سوم" },
      { key: "AcademyTitle", settingKey: "home.academy_title", label: "عنوان بنر آکادمی" },
      { key: "AcademyStudentCta", settingKey: "home.academy_student_cta", label: "متن دکمه دانشجو" },
      { key: "AcademyInstructorCta", settingKey: "home.academy_instructor_cta", label: "متن دکمه مدرس" },
      { key: "BlogTitle", settingKey: "home.blog_title", label: "عنوان آخرین مقالات" },
      { key: "BlogSubtitle", settingKey: "home.blog_subtitle", label: "زیرعنوان آخرین مقالات" },
    ],
  },
};

/** Placeholder icon rendered when an image slot without a default fallback is empty. */
var SETTINGS_IMAGE_PLACEHOLDER = "/admin/assets/media/svg/files/blank-image.svg";

/** Maximum uploaded image file size permitted (matches backend FileStorage cap). */
var SETTINGS_IMAGE_MAX_BYTES = 10 * 1024 * 1024;

/** Tracks in-modal preview state for each image field (`src`, picked `file`, `removed` flag). */
var settingsImageState = {};

/**
 * Resolves the active settings group key from the page card element.
 * @returns {string|null} Group key such as "general" or "home", or null when absent.
 */
function settingsGroupKey() {
  var page = document.getElementById("kt_settings_page");
  return page ? page.getAttribute("data-settings-group") : null;
}

/**
 * Returns the configuration descriptor for the current settings page.
 * @returns {object|null} Matching group object from SETTINGS_GROUPS, or null.
 */
function settingsConfig() {
  return SETTINGS_GROUPS[settingsGroupKey()] || null;
}

/**
 * Reads the Razor antiforgery token emitted by @Html.AntiForgeryToken().
 * @returns {string} Token string sent in the RequestVerificationToken header.
 */
function getAntiForgeryToken() {
  var input = document.querySelector('input[name="__RequestVerificationToken"]');
  return input ? input.value : "";
}

/**
 * Builds the Razor Page handler URL for the active settings page.
 * @param {string} name Page handler suffix (e.g. "SaveGroup").
 * @returns {string} Root-relative endpoint URL including the `?handler=` query parameter.
 */
function handlerUrl(name) {
  var base = window.location.pathname.replace(/\/$/, "");
  return base + "?handler=" + encodeURIComponent(name);
}
//#endregion

//#region Read-only View <-> Modal
/**
 * Reads the persisted value stored in a read-only view element's `data-value` attribute.
 * @param {string} key Field suffix (e.g. "SiteTitle").
 * @returns {string} Stored string value, or empty string when unset.
 */
function getSettingValue(key) {
  var el = document.getElementById("View_" + key);
  return el ? el.getAttribute("data-value") || "" : "";
}

/**
 * Synchronizes a read-only view element on the page after a successful server save.
 * @param {object} field Field descriptor entry from SETTINGS_GROUPS.
 * @param {string|null} value Newly saved value returned by the server.
 */
function setSettingValue(field, value) {
  var el = document.getElementById("View_" + field.key);
  if (!el) return;

  var normalized = value === null || value === undefined ? "" : String(value);
  el.setAttribute("data-value", normalized);

  if (field.type === "image" || el.tagName === "IMG") {
    if (normalized.length > 0) {
      el.classList.remove("opacity-50");
      el.src = normalized;
    } else if (field.defaultSrc) {
      el.classList.remove("opacity-50");
      el.src = field.defaultSrc;
    } else {
      el.classList.add("opacity-50");
      el.src = SETTINGS_IMAGE_PLACEHOLDER;
    }
    return;
  }

  el.textContent = normalized.length ? normalized : "—";
  el.classList.toggle("text-muted", normalized.length === 0);
}

/**
 * Populates every input and image preview inside the edit modal from the current view state and opens it.
 */
function openSettingsModal() {
  var cfg = settingsConfig();
  if (!cfg) return;

  cfg.fields.forEach(function (field) {
    if (field.type === "image") {
      var raw = getSettingValue(field.key);
      settingsImageState[field.key] = {
        src: raw || field.defaultSrc || "",
        file: null,
        removed: false,
      };
      resetSettingsImageInput(field.key);
      renderSettingsImagePreview(field.key, field);
      return;
    }

    $("#Form_" + field.key)
      .val(getSettingValue(field.key))
      .removeClass("is-invalid");
  });

  AdminCrud.Utils.showModal("kt_modal_settings_edit");
}
//#endregion

//#region Image Fields (picker + preview)
/**
 * Clears the native file input element so re-selecting the same file still fires `change`.
 * @param {string} key Image field suffix (e.g. "LogoDark").
 */
function resetSettingsImageInput(key) {
  $("#Form_" + key + "File").val("");
}

/**
 * Updates the modal image preview element to reflect `settingsImageState[key]`.
 * @param {string} key Image field suffix.
 * @param {object|null} field Optional field descriptor carrying a defaultSrc fallback.
 */
function renderSettingsImagePreview(key, field) {
  var state = settingsImageState[key];
  if (!state) return;

  var preview = document.getElementById("Form_" + key + "_preview");
  if (!preview) return;

  var fallback = field && field.defaultSrc ? field.defaultSrc : SETTINGS_IMAGE_PLACEHOLDER;
  if (state.src && state.src.length > 0) {
    preview.src = state.src;
    preview.classList.remove("opacity-50");
  } else {
    preview.src = fallback;
    preview.classList.toggle("opacity-50", !(field && field.defaultSrc));
  }
}

/**
 * Looks up a field descriptor by suffix inside the current page's configuration.
 * @param {string} key Field suffix to locate.
 * @returns {object|null} Matching descriptor object, or null when missing.
 */
function findField(key) {
  var cfg = settingsConfig();
  if (!cfg) return null;
  return cfg.fields.find(function (f) { return f.key === key; }) || null;
}

/**
 * Validates file type/size for a selected image and shows a local blob preview in the modal.
 * @param {HTMLInputElement} input File input triggering the change event.
 * @param {string} key Image field suffix (e.g. "LogoDark").
 */
function previewSettingsImage(input, key) {
  if (!input.files || !input.files[0]) return;
  var file = input.files[0];

  if (!isImageFile(file)) {
    toastr.error("فقط فایل تصویری (PNG، JPG یا WebP) مجاز است.", "خطا");
    input.value = "";
    return;
  }
  if (file.size > SETTINGS_IMAGE_MAX_BYTES) {
    toastr.error("حجم تصویر باید حداکثر ۱۰ مگابایت باشد.", "خطا");
    input.value = "";
    return;
  }

  settingsImageState[key] = {
    src: URL.createObjectURL(file),
    file: file,
    removed: false,
  };
  renderSettingsImagePreview(key, findField(key));
}

/**
 * Marks an image field for removal (falling back to template defaults on save when applicable).
 * @param {string} key Image field suffix to clear.
 */
function clearSettingsImage(key) {
  settingsImageState[key] = { src: "", file: null, removed: true };
  resetSettingsImageInput(key);
  renderSettingsImagePreview(key, findField(key));
}
//#endregion

//#region Save (current group)
/**
 * Validates all modal inputs, constructs multipart FormData with edited values, uploaded files
 * and cleared keys, submits them to `?handler=SaveGroup`, and refreshes the read-only card.
 */
function saveSettings() {
  var cfg = settingsConfig();
  if (!cfg) return;

  var form = new FormData();
  var errors = [];

  cfg.fields.forEach(function (field) {
    if (field.type === "image") {
      var state = settingsImageState[field.key] || { src: "", file: null, removed: false };
      if (state.removed) {
        form.append("clearedKeys", field.settingKey);
      } else if (state.file) {
        form.append("files[" + field.settingKey + "]", state.file);
      }
      return;
    }

    var $input = $("#Form_" + field.key);
    var value = String($input.val() || "").trim();
    $input.removeClass("is-invalid");

    if (field.required && value.length === 0) {
      errors.push("فیلد «" + field.label + "» الزامی است.");
      $input.addClass("is-invalid");
      return;
    }
    if (value.length > 0 && field.validate && !field.validate(value)) {
      errors.push("مقدار فیلد «" + field.label + "» معتبر نیست.");
      $input.addClass("is-invalid");
      return;
    }

    form.append("values[" + field.settingKey + "]", value);
  });

  if (errors.length) {
    toastr.error(errors[0], "خطا");
    return;
  }

  var btn = document.getElementById("kt_settings_submit");
  btn.setAttribute("data-kt-indicator", "on");
  btn.disabled = true;

  $.ajax({
    url: handlerUrl("SaveGroup"),
    type: "POST",
    data: form,
    processData: false,
    contentType: false,
    headers: { RequestVerificationToken: getAntiForgeryToken() },
  })
    .done(function (res) {
      if (!res || !res.isSuccess) {
        toastr.error((res && res.message) || "خطا در ذخیره تنظیمات.", "خطا");
        return;
      }

      var savedValues = (res.data && res.data.values) || {};
      cfg.fields.forEach(function (field) {
        if (Object.prototype.hasOwnProperty.call(savedValues, field.settingKey)) {
          setSettingValue(field, savedValues[field.settingKey]);
        }
      });

      if (res.data) {
        if (res.data.lastUpdatedText) {
          $("#Settings_LastUpdatedText").text(res.data.lastUpdatedText);
        }
        if (res.data.lastUpdatedBy) {
          $("#Settings_LastUpdatedBy").text(res.data.lastUpdatedBy);
        }
      }

      AdminCrud.Utils.hideModal("kt_modal_settings_edit");
      toastr.success(cfg.saved, "موفق");
    })
    .fail(function (xhr) {
      var msg =
        (xhr && xhr.responseJSON && xhr.responseJSON.message) ||
        "خطا در ذخیره تنظیمات.";
      toastr.error(msg, "خطا");
    })
    .always(function () {
      btn.removeAttribute("data-kt-indicator");
      btn.disabled = false;
    });
}
//#endregion

//#region Field Validators
/**
 * Checks whether the picked file matches the image formats decoded server-side (PNG, JPG, WebP).
 * @param {File} file Uploaded file descriptor from `<input type="file">`.
 * @returns {boolean} True when MIME type or extension is supported.
 */
function isImageFile(file) {
  if (/^image\/(png|jpeg|webp)$/i.test(file.type)) return true;
  return /\.(png|jpe?g|webp)$/i.test(file.name || "");
}

/**
 * Validates basic email format.
 * @param {string} value Candidate email address.
 * @returns {boolean} True if well-formed.
 */
function isEmail(value) {
  return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value);
}

/**
 * Validates telephone input containing at least 8 Latin or Persian digits.
 * @param {string} value Candidate telephone string.
 * @returns {boolean} True when format and digit count are valid.
 */
function isPhone(value) {
  var normalized = normalizeDigits(value);
  if (!/^[\d\s()+-]+$/.test(normalized)) return false;
  return normalized.replace(/\D/g, "").length >= 8;
}

/**
 * Validates that optional URL settings use an explicit HTTP or HTTPS scheme.
 * @param {string} value Candidate URL string.
 * @returns {boolean} True when starting with `http://` or `https://`.
 */
function isHttpUrl(value) {
  return /^https?:\/\/.+/i.test(value);
}

/**
 * Converts Persian/Arabic numerals to ASCII digits for client-side numeric checks.
 * @param {string} text Raw text entered by user.
 * @returns {string} ASCII-normalized string.
 */
function normalizeDigits(text) {
  return String(text || "")
    .replace(/[۰-۹]/g, function (d) { return String("۰۱۲۳۴۵۶۷۸۹".indexOf(d)); })
    .replace(/[٠-٩]/g, function (d) { return String("٠١٢٣٤٥٦٧٨٩".indexOf(d)); });
}
//#endregion
//#endregion
