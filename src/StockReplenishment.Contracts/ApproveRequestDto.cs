using System.ComponentModel.DataAnnotations;

namespace StockReplenishment.Contracts;

public sealed class ApproveRequestDto
{
    [Required]
    [StringLength(100)]
    [Display(Name = "Reviewer")]
    public string ReviewedBy { get; set; } = string.Empty;
}
