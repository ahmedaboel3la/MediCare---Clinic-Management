namespace MediCare.Web;

/// <summary>
/// Marker for the one shared translation file: Resources/SharedResource.ar.resx.
/// Keys are the English texts themselves, so English needs no file (a missing key shows the key)
/// and adding Arabic for a new text = one new entry in the .resx.
/// Use it in views as @L["Text"] (injected in _ViewImports) and in C# as IStringLocalizer&lt;SharedResource&gt;.
/// </summary>
public class SharedResource
{
}
