using WxKit;

namespace Settings;

internal static class Languages {
	// Must match the catalogs' name, which is the assembly's.
	private const string Domain = "Settings";

	public static string Current => Translations.Current?.GetBestTranslation(Domain) ?? "en";

	// Set a window's direction before making its contents.
	public static bool IsRightToLeft => LanguageInfo.Find(Current)?.LayoutDirection == LayoutDirection.RightToLeft;

	public static void Use(string language) => Translations.Use(Domain, language.Length == 0 ? null : language);

	public static List<(string Code, string Name)> Available() {
		IEnumerable<string> codes = Translations.Current?.GetAvailableTranslations(Domain) ?? [];
		return [.. codes.Prepend("en").Distinct().Select(static code => (code, LanguageInfo.Find(code)?.NativeName ?? code)).OrderBy(static language => language.Item2, StringComparer.CurrentCultureIgnoreCase)];
	}
}
