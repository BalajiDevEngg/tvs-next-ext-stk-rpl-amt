using System.ComponentModel.DataAnnotations;

namespace StockReplenishment.Contracts;

public sealed class RequestDraftDto
{
    [Range(1, int.MaxValue, ErrorMessage = "Select a stock location.")]
    public int LocationId { get; set; }

    [EnumDataType(typeof(RequestPriority))]
    public RequestPriority Priority { get; set; } = RequestPriority.Normal;

    [Required]
    [StringLength(100)]
    [Display(Name = "Requested by")]
    public string RequestedBy { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Notes { get; set; }

    [Required]
    [MinLength(1, ErrorMessage = "Add at least one line item.")]
    [MaxLength(50, ErrorMessage = "A request can have at most 50 line items.")]
    public List<RequestLineDraftDto> Lines { get; set; } = [];
}
