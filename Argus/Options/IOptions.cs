namespace Argus.Options;

public interface IOptions
{
    public ApplicationOptions ApplicationOptions { get; }
    public bool WasReset { get; }
}
