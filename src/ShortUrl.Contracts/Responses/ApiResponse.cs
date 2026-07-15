namespace ShortUrl.Contracts.Responses;

/// <summary>
/// Generic API response wrapper
/// </summary>
public sealed record ApiResponse<T>
{
    /// <summary>
    /// Indicates if the request was successful
    /// </summary>
    public required bool Success { get; init; }

    /// <summary>
    /// The response data
    /// </summary>
    public T? Data { get; init; }

    /// <summary>
    /// Error message if not successful
    /// </summary>
    public string? Error { get; init; }

    /// <summary>
    /// Additional error details
    /// </summary>
    public Dictionary<string, string[]>? Errors { get; init; }

    /// <summary>
    /// Timestamp of the response
    /// </summary>
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;

    public static ApiResponse<T> Ok(T data) => new()
    {
        Success = true,
        Data = data
    };

    public static ApiResponse<T> Fail(string error) => new()
    {
        Success = false,
        Error = error
    };

    public static ApiResponse<T> Fail(string error, Dictionary<string, string[]> errors) => new()
    {
        Success = false,
        Error = error,
        Errors = errors
    };
}
