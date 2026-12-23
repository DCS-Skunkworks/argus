using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using RentADeveloper.ResXLocalization;
using RentADeveloper.ResXLocalization.MessageFormat;

namespace Argus.Services;

public class LanguageService : ILanguageService
{
    public LanguageService()
    {
        Localizer.Current.UseMessageFormat();
    }

    public IReadOnlyList<Language> Supported { get; } =
    [new("en-US", "English"), new("fr-FR", "Français")];

    public Language Current =>
        Supported.First(l => l.Code == Localizer.Current.CurrentCulture.Name);

    public void Apply(string? code)
    {
        var prefix = (code ?? CultureInfo.CurrentUICulture.Name).Split('-')[0];
        var language = Supported.FirstOrDefault(l => l.Code.Split('-')[0] == prefix)
            ?? Supported[0];
        Localizer.Current.CurrentCulture = new CultureInfo(language.Code);
    }
}
