namespace CoreDemoProject.Helpers;

/// <summary>
/// Holds per-request correlation metadata shared across Controller, BL, and Db layers.
/// </summary>
public interface ICorrelationContext
{
    string CorrelationId { get; set; }
}

public sealed class CorrelationContext : ICorrelationContext
{
    public string CorrelationId { get; set; } = string.Empty;
}