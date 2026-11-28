using System.ComponentModel.DataAnnotations;

namespace StockReplenishment.Contracts;

public sealed class FulfillRequestDto
{
    [Required]
    [MinLength(1, ErrorMessage = "Provide a fulfilled quantity for every line.")]
    public List<FulfilledLineDto> Lines { get; set; } = [];
}
