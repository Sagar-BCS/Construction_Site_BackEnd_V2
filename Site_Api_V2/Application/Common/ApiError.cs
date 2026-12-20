namespace Site_Api_V2.Application.Common;

/// <summary>Structured error descriptor mapped by the global exception handler to ProblemDetails.</summary>
public sealed record ApiError(
    string Code,
    string Message,
    int StatusCode);
