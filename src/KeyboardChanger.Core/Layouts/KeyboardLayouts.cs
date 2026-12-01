namespace KeyboardChanger.Core.Layouts;

/// <summary>
/// The built-in layouts shipped with the application: US English and the two
/// Persian layouts that Windows installs for the fa-IR input language.
/// </summary>
public static class KeyboardLayouts
{
    private const string ResourcePrefix = "KeyboardChanger.Core.Layouts.Data.";

    /// <summary>US English (KLID 00000409).</summary>
    public static KeyboardLayout UsEnglish { get; } =
        Load("kbdus.xml", "00000409", "US English", "en-US");

    /// <summary>
    /// Persian (Standard), KLID 00050429, the layout that types Persian digits
    /// ۰-۹ and places پ on the M key.
    /// </summary>
    public static KeyboardLayout PersianStandard { get; } =
        Load("kbdfar.xml", "00050429", "Persian (Standard)", "fa-IR");

    /// <summary>
    /// Persian, KLID 00000429, the legacy Windows layout that types ASCII digits,
    /// places پ on the backslash key and ئ on the M key.
    /// </summary>
    public static KeyboardLayout PersianLegacy { get; } =
        Load("kbdfa.xml", "00000429", "Persian", "fa-IR");

    /// <summary>The Persian layout used unless the user or the active window says otherwise.</summary>
    public static KeyboardLayout DefaultPersian => PersianStandard;

    /// <summary>Creates a converter for text typed with the English layout on a Persian layout.</summary>
    public static KeyboardLayoutConverter EnglishToPersian(KeyboardLayout? persianLayout = null) =>
        new(UsEnglish, persianLayout ?? DefaultPersian, KeyboardLayoutConverterOptions.Default);

    /// <summary>Creates a converter for text typed with a Persian layout on the English layout.</summary>
    public static KeyboardLayoutConverter PersianToEnglish(KeyboardLayout? persianLayout = null) =>
        new(persianLayout ?? DefaultPersian, UsEnglish, KeyboardLayoutConverterOptions.PersianSource);

    private static KeyboardLayout Load(string fileName, string id, string name, string languageTag) =>
        KeyboardLayoutXmlLoader.LoadEmbeddedResource(
            typeof(KeyboardLayouts).Assembly,
            ResourcePrefix + fileName,
            id,
            name,
            languageTag);
}
