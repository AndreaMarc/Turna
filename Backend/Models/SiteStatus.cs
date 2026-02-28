namespace Turna.Backend.Models;

/// <summary>
/// Rappresenta lo stato di apertura/chiusura di una sede
/// </summary>
public class SiteStatus
{
    public int Id { get; set; }

    /// <summary>
    /// ID della sede
    /// </summary>
    public int SiteId { get; set; }

    /// <summary>
    /// Indica se la sede è attualmente aperta
    /// </summary>
    public bool IsOpen { get; set; }

    /// <summary>
    /// Data e ora dell'ultima modifica di stato
    /// </summary>
    public DateTime LastStatusChange { get; set; }

    /// <summary>
    /// ID dell'utente che ha effettuato l'ultima modifica
    /// </summary>
    public int ChangedByUserId { get; set; }

    /// <summary>
    /// Note opzionali (es. "Chiusura anticipata per maltempo")
    /// </summary>
    public string? Notes { get; set; }

    // Navigation properties
    public virtual Site Site { get; set; } = null!;
    public virtual User ChangedByUser { get; set; } = null!;
}

/// <summary>
/// Storico delle aperture/chiusure
/// </summary>
public class SiteStatusHistory
{
    public int Id { get; set; }
    public int SiteId { get; set; }
    public bool WasOpened { get; set; } // true = apertura, false = chiusura
    public DateTime Timestamp { get; set; }
    public int ChangedByUserId { get; set; }
    public string? Notes { get; set; }

    // Navigation properties
    public virtual Site Site { get; set; } = null!;
    public virtual User ChangedByUser { get; set; } = null!;
}
