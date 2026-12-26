namespace Argus.Options;

public interface IOptions
{
    public ApplicationOptions ApplicationOptions { get; }
    public bool IsFailed { get; }
    public string FilePath { get; }
}
