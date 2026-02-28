namespace Turna.Backend.Models;

/// <summary>
/// Wrapper standard per le risposte API
/// </summary>
/// <typeparam name="T">Tipo di dato nella risposta</typeparam>
public class ApiResponse<T>
{
    /// <summary>
    /// Indica se l'operazione è andata a buon fine
    /// </summary>
    public bool Success { get; set; }

    /// <summary>
    /// Dati della risposta
    /// </summary>
    public T? Data { get; set; }

    /// <summary>
    /// Messaggio descrittivo
    /// </summary>
    public string Message { get; set; } = string.Empty;

    /// <summary>
    /// Array di errori (se presenti)
    /// </summary>
    public string[]? Errors { get; set; }

    /// <summary>
    /// Timestamp della risposta
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
}

/// <summary>
/// Risposta paginata per liste
/// </summary>
public class PagedResponse<T> : ApiResponse<IEnumerable<T>>
{
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
    public int TotalPages { get; set; }
}
