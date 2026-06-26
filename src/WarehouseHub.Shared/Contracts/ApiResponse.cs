namespace WarehouseHub.Shared.Contracts;

/// <summary>
/// Standard API response wrapper.
/// </summary>
/// <typeparam name="T">Payload type.</typeparam>
public sealed class ApiResponse<T>
{
    /// <summary>
    /// Gets or sets whether request succeeded.
    /// </summary>
    public required bool Success { get; init; }

    /// <summary>
    /// Gets or sets response message.
    /// </summary>
    public required string Message { get; init; }

    /// <summary>
    /// Gets or sets response payload.
    /// </summary>
    public T? Data { get; init; }

    /// <summary>
    /// Gets or sets validation or business errors.
    /// </summary>
    public IReadOnlyCollection<string> Errors { get; init; } = Array.Empty<string>();

    /// <summary>
    /// Gets or sets request trace id.
    /// </summary>
    public required string TraceId { get; init; }

    /// <summary>
    /// Gets or sets UTC timestamp.
    /// </summary>
    public DateTime Timestamp { get; init; } = DateTime.UtcNow;

    /// <summary>
    /// Creates a success response.
    /// </summary>
    public static ApiResponse<T> Ok(T? data, string message, string traceId) =>
        new()
        {
            Success = true,
            Message = message,
            Data = data,
            TraceId = traceId
        };

    /// <summary>
    /// Creates a failure response.
    /// </summary>
    public static ApiResponse<T> Fail(string message, string traceId, IEnumerable<string>? errors = null) =>
        new()
        {
            Success = false,
            Message = message,
            Errors = errors?.ToArray() ?? Array.Empty<string>(),
            TraceId = traceId
        };
}
