using System.ComponentModel.DataAnnotations;

namespace StockReplenishment.Api.StockChecks;

public sealed class StockCheckOptions : IValidatableObject
{
    public const string SectionName = "StockCheck";

    public TimeSpan MinimumDelay { get; set; } = TimeSpan.FromSeconds(3);

    public TimeSpan MaximumDelay { get; set; } = TimeSpan.FromSeconds(8);

    [Range(0d, 1d)]
    public double FailureRate { get; set; } = 0.1;

    public TimeSpan Timeout { get; set; } = TimeSpan.FromSeconds(15);

    [Range(1, 32)]
    public int MaxConcurrency { get; set; } = 4;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MinimumDelay < TimeSpan.Zero || MinimumDelay > MaximumDelay)
        {
            yield return new ValidationResult(
                "MinimumDelay must be zero or more and not greater than MaximumDelay.",
                [nameof(MinimumDelay), nameof(MaximumDelay)]);
        }

        if (Timeout <= TimeSpan.Zero)
        {
            yield return new ValidationResult("Timeout must be greater than zero.", [nameof(Timeout)]);
        }
    }
}
