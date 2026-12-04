using Whyland.Sms.Templates;

namespace Whyland.Sms.Controllers;

/// <summary>Template curation for the dashboard.</summary>
/// <param name="store">Template store.</param>
/// <param name="renderer">Placeholder engine used by the preview.</param>
/// <param name="time">Clock for the stored timestamps.</param>
public class TemplatesController(
    ISmsStore store,
    SmsTemplateRenderer renderer,
    TimeProvider time
) : PanelController
{
    /// <summary>All templates, ordered by code.</summary>
    /// <param name="saved">The saved.</param>
    /// <returns>The rendered view.</returns>
    public IActionResult Index(string? saved)
    {
        if (saved is not null)
        {
            ViewBag.Saved = saved;
        }

        return View(store.ListTemplates());
    }

    /// <summary>Blank create form.</summary>
    /// <returns>The rendered view.</returns>
    [HttpGet]
    public IActionResult Create() => View("Edit", new TemplateFormViewModel { IsNew = true });

    /// <summary>Stores a new template.</summary>
    /// <param name="form">The form.</param>
    /// <returns>A redirect to the follow-up action.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Create(TemplateFormViewModel form)
    {
        ValidateAgainstEditor(form);

        if (!ModelState.IsValid)
        {
            form.IsNew = true;
            return View("Edit", form);
        }

        var now = time.GetUtcNow().UtcDateTime;
        var template = SmsTemplateEditor.Build(form.Code!, form.ToRequest(), now, now);

        if (!store.TryAddTemplate(template))
        {
            ModelState.AddModelError(nameof(form.Code), "این کد قبلاً ثبت شده است؛ یکی دیگر انتخاب کنید.");
            form.IsNew = true;
            return View("Edit", form);
        }

        return RedirectToAction(nameof(Index), new { saved = "created" });
    }

    /// <summary>Loads an existing template into the form.</summary>
    /// <param name="code">The code.</param>
    /// <returns>The edit page pre-filled with the stored template.</returns>
    [HttpGet]
    public IActionResult Edit(string code) =>
        store.FindTemplate(code) is { } template
            ? View("Edit", TemplateFormViewModel.From(template))
            : NotFound();

    /// <summary>Replaces an existing template's fields.</summary>
    /// <param name="code">The code.</param>
    /// <param name="form">The form.</param>
    /// <returns>A redirect to the follow-up action.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Edit(string code, TemplateFormViewModel form)
    {
        var existing = store.FindTemplate(code);

        if (existing is null)
        {
            return NotFound();
        }

        ValidateAgainstEditor(form);

        if (!ModelState.IsValid)
        {
            form.IsNew = false;
            form.Code = code;
            return View("Edit", form);
        }

        var updated = SmsTemplateEditor.Build(code, form.ToRequest(), existing.CreatedAt, time.GetUtcNow().UtcDateTime);
        store.TryUpdateTemplate(code, updated);

        return RedirectToAction(nameof(Index), new { saved = "updated" });
    }

    /// <summary>Renders the submitted body with sample values so the curator sees the result.</summary>
    /// <param name="form">The form.</param>
    /// <returns>The rendered view.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Preview(TemplateFormViewModel form)
    {
        ValidateAgainstEditor(form);

        if (!ModelState.IsValid)
        {
            return View("Edit", form);
        }

        var now = time.GetUtcNow().UtcDateTime;
        var draft = SmsTemplateEditor.Build(form.Code!, form.ToRequest(), now, now);
        var outcome = renderer.Render(draft, SampleValues(draft));

        ViewBag.Preview = outcome;
        return View("Edit", form);
    }

    /// <summary>Removes a template; sending with it then fails as TemplateNotFound.</summary>
    /// <param name="code">The code.</param>
    /// <returns>A redirect to the follow-up action.</returns>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult Delete(string code)
    {
        var removed = store.TryDeleteTemplate(code);
        return RedirectToAction(nameof(Index), new { saved = removed ? "deleted" : "missing" });
    }

    private void ValidateAgainstEditor(TemplateFormViewModel form)
    {
        if (!SmsTemplateEditor.IsAllowedCode(form.Code))
        {
            ModelState.AddModelError(nameof(form.Code), $"کد باید با الگوی {SmsTemplateEditor.CodePattern} بخواند.");
            return;
        }

        var reason = SmsTemplateEditor.Validate(form.ToRequest());

        if (reason is not null)
        {
            ModelState.AddModelError(nameof(form.Content), reason);
        }
    }

    /// <summary>Placeholder values for the preview: the declared default when it parses as the declared type, otherwise a sample. Nothing here is ever stored or sent.</summary>
    /// <param name="template">The template.</param>
    /// <returns>The sample values for every declared placeholder.</returns>
    private static IReadOnlyDictionary<string, JsonElement> SampleValues(SmsTemplateRecord template)
    {
        var values = new Dictionary<string, JsonElement>(StringComparer.Ordinal);

        foreach (var parameter in template.Parameters.Values)
        {
            var isInteger = parameter.Type.Equals("integer", StringComparison.OrdinalIgnoreCase);
            var candidate = parameter.DefaultValue;

            if (isInteger && int.TryParse(candidate, out var number))
            {
                values[parameter.Name] = JsonSerializer.SerializeToElement(number);
                continue;
            }

            if (!isInteger && !string.IsNullOrWhiteSpace(candidate))
            {
                values[parameter.Name] = JsonSerializer.SerializeToElement(candidate);
                continue;
            }

            values[parameter.Name] = isInteger
                ? JsonSerializer.SerializeToElement(123456)
                : JsonSerializer.SerializeToElement("نمونه");
        }

        return values;
    }
}
