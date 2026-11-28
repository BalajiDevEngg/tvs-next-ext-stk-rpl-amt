using System.ComponentModel.DataAnnotations;

namespace StockReplenishment.Contracts;

public sealed class RejectRequestDto
{
    [Required]
    [StringLength(100)]
    [Display(Name = "Reviewer")]
    public string ReviewedBy { get; set; } = string.Empty;

    [Required(ErrorMessage = "A rejection reason is required.")]
    [StringLength(500)]
    public string Reason { get; set; } = string.Empty;
}
