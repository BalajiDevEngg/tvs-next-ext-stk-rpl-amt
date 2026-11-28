using StockReplenishment.Contracts;

namespace StockReplenishment.Api.Domain;

public sealed class ReplenishmentRequest
{
    private const string LinesField = "Lines";

    private readonly List<ReplenishmentRequestLine> _lines = [];

    private ReplenishmentRequest()
    {
    }

    public int Id { get; private set; }

    public int LocationId { get; private set; }

    public StockLocation Location { get; private set; } = null!;

    public RequestPriority Priority { get; private set; }

    public RequestStatus Status { get; private set; }

    public string RequestedBy { get; private set; } = string.Empty;

    public string? Notes { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? SubmittedAtUtc { get; private set; }

    public string? ReviewedBy { get; private set; }

    public DateTime? ReviewedAtUtc { get; private set; }

    public string? RejectionReason { get; private set; }

    public DateTime? FulfilledAtUtc { get; private set; }

    public StockCheckStatus StockCheckStatus { get; private set; }

    public DateTime? StockCheckCompletedAtUtc { get; private set; }

    public string? StockCheckError { get; private set; }

    public Guid Version { get; private set; }

    public IReadOnlyCollection<ReplenishmentRequestLine> Lines => _lines.AsReadOnly();

    public static ReplenishmentRequest CreateDraft(
        StockLocation location,
        RequestPriority priority,
        string requestedBy,
        string? notes,
        IReadOnlyCollection<LineItem> lines,
        DateTime nowUtc)
    {
        var request = new ReplenishmentRequest
        {
            Status = RequestStatus.Draft,
            StockCheckStatus = StockCheckStatus.NotStarted,
            CreatedAtUtc = nowUtc
        };

        request.SetDetails(location, priority, requestedBy, notes, lines);
        return request;
    }

    public void UpdateDraft(
        StockLocation location,
        RequestPriority priority,
        string requestedBy,
        string? notes,
        IReadOnlyCollection<LineItem> lines)
    {
        EnsureStatus(RequestStatus.Draft, "Only draft requests can be edited.");
        SetDetails(location, priority, requestedBy, notes, lines);
    }

    public void Submit(DateTime nowUtc)
    {
        EnsureStatus(RequestStatus.Draft, "Only draft requests can be submitted.");

        Status = RequestStatus.Submitted;
        SubmittedAtUtc = nowUtc;
        StartStockCheck();
    }

    public void RetryStockCheck()
    {
        if (Status != RequestStatus.Submitted || StockCheckStatus != StockCheckStatus.Failed)
        {
            throw new InvalidRequestStateException("Only a failed stock check on a submitted request can be retried.");
        }

        StartStockCheck();
    }

    public void CompleteStockCheck(IReadOnlyDictionary<string, decimal> availableByArticle, DateTime nowUtc)
    {
        EnsureStockCheckPending();

        foreach (var line in _lines)
        {
            line.SetAvailableQuantity(availableByArticle.GetValueOrDefault(line.ArticleNumber));
        }

        StockCheckStatus = EvaluateAvailability();
        StockCheckCompletedAtUtc = nowUtc;
        StockCheckError = null;
    }

    public void FailStockCheck(string error, DateTime nowUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(error);
        EnsureStockCheckPending();

        StockCheckStatus = StockCheckStatus.Failed;
        StockCheckCompletedAtUtc = nowUtc;
        StockCheckError = error;
    }

    public void Approve(string reviewedBy, DateTime nowUtc)
    {
        EnsureStatus(RequestStatus.Submitted, "Only submitted requests can be approved.");

        if (StockCheckStatus == StockCheckStatus.Pending)
        {
            throw new InvalidRequestStateException("The stock availability check is still in progress.");
        }

        if (StockCheckStatus == StockCheckStatus.Failed)
        {
            throw new InvalidRequestStateException("The stock availability check failed. Retry the check before approving.");
        }

        Status = RequestStatus.Approved;
        RecordReview(reviewedBy, nowUtc);
    }

    public void Reject(string reviewedBy, string reason, DateTime nowUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reason);
        EnsureStatus(RequestStatus.Submitted, "Only submitted requests can be rejected.");

        Status = RequestStatus.Rejected;
        RejectionReason = reason.Trim();
        RecordReview(reviewedBy, nowUtc);
    }

    public void Fulfill(IReadOnlyCollection<FulfilledQuantity> quantities, DateTime nowUtc)
    {
        EnsureStatus(RequestStatus.Approved, "Only approved requests can be fulfilled.");

        if (quantities.DistinctBy(q => q.ArticleNumber).Count() != quantities.Count)
        {
            throw new DomainValidationException(LinesField, "Each article can only be listed once.");
        }

        var fulfilledByArticle = quantities.ToDictionary(q => q.ArticleNumber, q => q.Quantity);

        if (fulfilledByArticle.Count != _lines.Count || _lines.Any(l => !fulfilledByArticle.ContainsKey(l.ArticleNumber)))
        {
            throw new DomainValidationException(LinesField, "Provide a fulfilled quantity for every line of the request.");
        }

        foreach (var line in _lines)
        {
            var quantity = fulfilledByArticle[line.ArticleNumber];
            if (quantity < 0 || quantity > line.RequestedQuantity)
            {
                throw new DomainValidationException(
                    LinesField,
                    $"Fulfilled quantity for {line.ArticleNumber} must be between 0 and {line.RequestedQuantity:0.###}.");
            }
        }

        if (fulfilledByArticle.Values.All(q => q == 0))
        {
            throw new DomainValidationException(LinesField, "At least one line must have a fulfilled quantity.");
        }

        foreach (var line in _lines)
        {
            line.SetFulfilledQuantity(fulfilledByArticle[line.ArticleNumber]);
        }

        Status = RequestStatus.Fulfilled;
        FulfilledAtUtc = nowUtc;
    }

    private void SetDetails(
        StockLocation location,
        RequestPriority priority,
        string requestedBy,
        string? notes,
        IReadOnlyCollection<LineItem> lines)
    {
        ArgumentNullException.ThrowIfNull(location);
        ArgumentException.ThrowIfNullOrWhiteSpace(requestedBy);

        if (lines.Count == 0)
        {
            throw new DomainValidationException(LinesField, "A request needs at least one line item.");
        }

        if (lines.DistinctBy(l => l.ArticleNumber).Count() != lines.Count)
        {
            throw new DomainValidationException(LinesField, "Each article can only appear once per request.");
        }

        Location = location;
        LocationId = location.Id;
        Priority = priority;
        RequestedBy = requestedBy.Trim();
        Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();

        _lines.Clear();
        _lines.AddRange(lines.Select(item => new ReplenishmentRequestLine(item)));
    }

    private void StartStockCheck()
    {
        StockCheckStatus = StockCheckStatus.Pending;
        StockCheckCompletedAtUtc = null;
        StockCheckError = null;

        foreach (var line in _lines)
        {
            line.SetAvailableQuantity(null);
        }
    }

    private StockCheckStatus EvaluateAvailability()
    {
        if (_lines.All(l => l.IsFullyAvailable))
        {
            return StockCheckStatus.Available;
        }

        return _lines.Any(l => l.AvailableQuantity > 0)
            ? StockCheckStatus.PartiallyAvailable
            : StockCheckStatus.Unavailable;
    }

    private void RecordReview(string reviewedBy, DateTime nowUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(reviewedBy);

        ReviewedBy = reviewedBy.Trim();
        ReviewedAtUtc = nowUtc;
    }

    private void EnsureStatus(RequestStatus expected, string message)
    {
        if (Status != expected)
        {
            throw new InvalidRequestStateException(message);
        }
    }

    private void EnsureStockCheckPending()
    {
        if (StockCheckStatus != StockCheckStatus.Pending)
        {
            throw new InvalidRequestStateException("No stock check is in progress for this request.");
        }
    }
}
