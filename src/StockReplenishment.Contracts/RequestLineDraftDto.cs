using System.ComponentModel.DataAnnotations;

namespace StockReplenishment.Contracts;

public sealed class RequestLineDraftDto
{
    [Required]
    [StringLength(40)]
    [Display(Name = "Article number")]
    public string ArticleNumber { get; set; } = string.Empty;

    [Required]
    [StringLength(200)]
    public string Description { get; set; } = string.Empty;

    [Range(0.001, 100_000, ErrorMessage = "Quantity must be between 0.001 and 100000.")]
    public decimal Quantity { get; set; } = 1;
}
