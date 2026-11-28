using System.ComponentModel.DataAnnotations;

namespace StockReplenishment.Contracts;

public sealed class FulfilledLineDto
{
    [Required]
    [StringLength(40)]
    [Display(Name = "Article number")]
    public string ArticleNumber { get; set; } = string.Empty;

    [Range(0, 100_000)]
    public decimal Quantity { get; set; }
}
