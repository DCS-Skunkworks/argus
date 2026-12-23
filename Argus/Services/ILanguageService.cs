using System.Collections.Generic;

namespace Argus.Services;

public interface ILanguageService
{
    IReadOnlyList<Language> Supported { get; }
    Language Current { get; }
    void Apply(string? code);
}

public record Language(string Code, string Name);
