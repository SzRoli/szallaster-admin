using System.ComponentModel.DataAnnotations;

namespace foglalas.Models;

/// <summary>Egy "Egyedi ajánlat" kérés a csomagválasztó felületről — emailben is elmegy az üzemeltetőnek.</summary>
public class QuoteRequest
{
    public int Id { get; set; }

    public int PartnerId { get; set; }
    public Partner? Partner { get; set; }

    [Required, MaxLength(4000)]
    public string Message { get; set; } = "";

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
}
