namespace CPTrace.Core.Models;

public sealed class RpcEndpoint
{
    public required string ChainSlug { get; set; }
    public required string Name { get; set; }
    public required string Url { get; set; }
    public bool IsDefault { get; set; }
}
