namespace LostAndFound.Api.DTOs.Common;

/// <summary>
/// Standard response envelope used by every endpoint (success and error).
/// </summary>
public class ApiResponse<T>
{
    /// <summary>True for 2xx responses, false for error responses.</summary>
    public bool Success { get; set; }

    /// <summary>Human-readable result or error message.</summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>Response payload; null on errors.</summary>
    public T? Data { get; set; }

    /// <summary>Field-level validation errors keyed by field name; null when none.</summary>
    public Dictionary<string, string[]>? Errors { get; set; }

    public static ApiResponse<T> Ok(T data, string message = "Operation completed successfully.")
        => new() { Success = true, Message = message, Data = data };

    public static ApiResponse<T> Fail(string message, Dictionary<string, string[]>? errors = null)
        => new() { Success = false, Message = message, Errors = errors };
}
