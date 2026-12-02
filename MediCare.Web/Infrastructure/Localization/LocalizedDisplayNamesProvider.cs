using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.Extensions.Localization;

namespace MediCare.Web.Infrastructure.Localization;

/// <summary>
/// Labels for properties that have no [Display(Name = …)]: "PhoneNumber" → "Phone number", then translated.
/// (Properties with [Display] are already translated by data-annotations localization.)
/// The localizer is set once at startup (see Program.cs); it reads the current UI language on every call.
/// </summary>
public partial class LocalizedDisplayNamesProvider : IDisplayMetadataProvider
{
    public static IStringLocalizer? Localizer { get; set; }

    public void CreateDisplayMetadata(DisplayMetadataProviderContext context)
    {
        if (context.Key.MetadataKind != ModelMetadataKind.Property
            || context.DisplayMetadata.DisplayName is not null
            || context.Attributes.OfType<DisplayAttribute>().Any(a => a.Name is not null)
            || context.Attributes.OfType<DisplayNameAttribute>().Any())
            return;

        var text = Humanize(context.Key.Name!);
        context.DisplayMetadata.DisplayName = () => Localizer?[text].Value ?? text;
    }

    // "DateOfBirth" → "Date of birth", "Id" stays "Id".
    private static string Humanize(string name)
    {
        var words = SplitWords().Replace(name, " $1").Trim();
        return words.Length <= 1 ? words : char.ToUpperInvariant(words[0]) + words[1..].ToLowerInvariant();
    }

    [GeneratedRegex("(?<=[a-z0-9])([A-Z])")]
    private static partial Regex SplitWords();
}
