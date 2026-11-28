using StockReplenishment.Api.Domain;
using StockReplenishment.Contracts;

namespace StockReplenishment.Api.Tests.Domain;

[TestFixture]
public sealed class ReplenishmentRequestTests
{
    [Test]
    public void CreateDraft_ValidInput_StartsAsDraftWithNormalisedValues()
    {
        var request = ReplenishmentRequest.CreateDraft(
            TestData.Location(),
            RequestPriority.Urgent,
            " K. Murugan ",
            "  ",
            [new LineItem(" bolt-m8 ", " Hex bolt ", 5)],
            TestData.Now);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(request.Status, Is.EqualTo(RequestStatus.Draft));
            Assert.That(request.StockCheckStatus, Is.EqualTo(StockCheckStatus.NotStarted));
            Assert.That(request.RequestedBy, Is.EqualTo("K. Murugan"));
            Assert.That(request.Notes, Is.Null);
            Assert.That(request.Lines.Single().ArticleNumber, Is.EqualTo("BOLT-M8"));
        }
    }

    [Test]
    public void CreateDraft_DuplicateArticles_ThrowsValidationException()
    {
        LineItem[] lines = [new("BOLT-M8", "Hex bolt", 5), new("bolt-m8", "Hex bolt", 3)];

        var exception = Assert.Throws<DomainValidationException>(() =>
            ReplenishmentRequest.CreateDraft(TestData.Location(), RequestPriority.Normal, "K. Murugan", null, lines, TestData.Now));

        Assert.That(exception?.Field, Is.EqualTo("Lines"));
    }

    [Test]
    public void CreateDraft_NoLines_ThrowsValidationException()
    {
        Assert.Throws<DomainValidationException>(() =>
            ReplenishmentRequest.CreateDraft(TestData.Location(), RequestPriority.Normal, "K. Murugan", null, [], TestData.Now));
    }

    [Test]
    public void UpdateDraft_SubmittedRequest_ThrowsInvalidState()
    {
        var request = TestData.SubmittedRequest();

        Assert.Throws<InvalidRequestStateException>(() =>
            request.UpdateDraft(TestData.Location(), RequestPriority.Low, "K. Murugan", null, TestData.Lines()));
    }

    [Test]
    public void Submit_Draft_StartsStockCheck()
    {
        var request = TestData.DraftRequest();

        request.Submit(TestData.Now);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(request.Status, Is.EqualTo(RequestStatus.Submitted));
            Assert.That(request.SubmittedAtUtc, Is.EqualTo(TestData.Now));
            Assert.That(request.StockCheckStatus, Is.EqualTo(StockCheckStatus.Pending));
        }
    }

    [Test]
    public void Submit_AlreadySubmitted_ThrowsInvalidState()
    {
        var request = TestData.SubmittedRequest();

        Assert.Throws<InvalidRequestStateException>(() => request.Submit(TestData.Now));
    }

    [TestCase(10, 20, StockCheckStatus.Available)]
    [TestCase(10, 5, StockCheckStatus.PartiallyAvailable)]
    [TestCase(0, 0, StockCheckStatus.Unavailable)]
    public void CompleteStockCheck_SetsOverallAvailability(int boltStock, int nutStock, StockCheckStatus expected)
    {
        var request = TestData.SubmittedRequest();

        request.CompleteStockCheck(
            new Dictionary<string, decimal> { ["BOLT-M8"] = boltStock, ["NUT-M8"] = nutStock },
            TestData.Now);

        Assert.That(request.StockCheckStatus, Is.EqualTo(expected));
    }

    [Test]
    public void CompleteStockCheck_ArticleMissingFromResult_TreatsLineAsUnavailable()
    {
        var request = TestData.SubmittedRequest();

        request.CompleteStockCheck(new Dictionary<string, decimal> { ["BOLT-M8"] = 10 }, TestData.Now);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(request.StockCheckStatus, Is.EqualTo(StockCheckStatus.PartiallyAvailable));
            Assert.That(request.Lines.Single(l => l.ArticleNumber == "NUT-M8").AvailableQuantity, Is.Zero);
        }
    }

    [Test]
    public void CompleteStockCheck_NoCheckInProgress_ThrowsInvalidState()
    {
        var request = TestData.DraftRequest();

        Assert.Throws<InvalidRequestStateException>(() =>
            request.CompleteStockCheck(new Dictionary<string, decimal>(), TestData.Now));
    }

    [Test]
    public void Approve_StockCheckPending_ThrowsInvalidState()
    {
        var request = TestData.SubmittedRequest();

        Assert.Throws<InvalidRequestStateException>(() => request.Approve("S. Lakshmi", TestData.Now));
    }

    [Test]
    public void Approve_StockCheckFailed_ThrowsInvalidState()
    {
        var request = TestData.SubmittedRequest();
        request.FailStockCheck("Service unavailable", TestData.Now);

        Assert.Throws<InvalidRequestStateException>(() => request.Approve("S. Lakshmi", TestData.Now));
    }

    [Test]
    public void Approve_StockChecked_RecordsReview()
    {
        var request = TestData.CheckedRequest();

        request.Approve("S. Lakshmi", TestData.Now);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(request.Status, Is.EqualTo(RequestStatus.Approved));
            Assert.That(request.ReviewedBy, Is.EqualTo("S. Lakshmi"));
            Assert.That(request.ReviewedAtUtc, Is.EqualTo(TestData.Now));
        }
    }

    [Test]
    public void Reject_StockCheckPending_RecordsReason()
    {
        var request = TestData.SubmittedRequest();

        request.Reject("S. Lakshmi", " Station still has stock. ", TestData.Now);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(request.Status, Is.EqualTo(RequestStatus.Rejected));
            Assert.That(request.RejectionReason, Is.EqualTo("Station still has stock."));
            Assert.That(request.ReviewedBy, Is.EqualTo("S. Lakshmi"));
        }
    }

    [Test]
    public void Reject_Draft_ThrowsInvalidState()
    {
        var request = TestData.DraftRequest();

        Assert.Throws<InvalidRequestStateException>(() => request.Reject("S. Lakshmi", "Not needed", TestData.Now));
    }

    [Test]
    public void RetryStockCheck_AfterFailure_ResetsCheckToPending()
    {
        var request = TestData.SubmittedRequest();
        request.FailStockCheck("Service unavailable", TestData.Now);

        request.RetryStockCheck();

        using (Assert.EnterMultipleScope())
        {
            Assert.That(request.StockCheckStatus, Is.EqualTo(StockCheckStatus.Pending));
            Assert.That(request.StockCheckError, Is.Null);
        }
    }

    [Test]
    public void RetryStockCheck_CheckSucceeded_ThrowsInvalidState()
    {
        var request = TestData.CheckedRequest();

        Assert.Throws<InvalidRequestStateException>(request.RetryStockCheck);
    }

    [Test]
    public void Fulfill_Approved_RecordsQuantities()
    {
        var request = TestData.ApprovedRequest();

        request.Fulfill([new FulfilledQuantity("bolt-m8", 10), new FulfilledQuantity("NUT-M8", 15)], TestData.Now);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(request.Status, Is.EqualTo(RequestStatus.Fulfilled));
            Assert.That(request.FulfilledAtUtc, Is.EqualTo(TestData.Now));
            Assert.That(request.Lines.Select(l => l.FulfilledQuantity), Is.EquivalentTo(new decimal?[] { 10, 15 }));
        }
    }

    [Test]
    public void Fulfill_NotApproved_ThrowsInvalidState()
    {
        var request = TestData.CheckedRequest();

        Assert.Throws<InvalidRequestStateException>(() =>
            request.Fulfill([new FulfilledQuantity("BOLT-M8", 10), new FulfilledQuantity("NUT-M8", 20)], TestData.Now));
    }

    [TestCaseSource(nameof(InvalidFulfilments))]
    public void Fulfill_InvalidQuantities_ThrowsValidationException(FulfilledQuantity[] quantities)
    {
        var request = TestData.ApprovedRequest();

        Assert.Throws<DomainValidationException>(() => request.Fulfill(quantities, TestData.Now));
        Assert.That(request.Status, Is.EqualTo(RequestStatus.Approved));
    }

    private static IEnumerable<TestCaseData> InvalidFulfilments()
    {
        yield return Fulfilment("quantity above requested", ("BOLT-M8", 11), ("NUT-M8", 5));
        yield return Fulfilment("negative quantity", ("BOLT-M8", -1), ("NUT-M8", 5));
        yield return Fulfilment("missing line", ("BOLT-M8", 10));
        yield return Fulfilment("unknown article", ("BOLT-M8", 10), ("WASH-M8", 5));
        yield return Fulfilment("duplicate article", ("BOLT-M8", 10), ("bolt-m8", 1), ("NUT-M8", 5));
        yield return Fulfilment("nothing delivered", ("BOLT-M8", 0), ("NUT-M8", 0));
    }

    private static TestCaseData Fulfilment(string name, params (string ArticleNumber, int Quantity)[] lines) =>
        new TestCaseData((object)lines.Select(line => new FulfilledQuantity(line.ArticleNumber, line.Quantity)).ToArray())
            .SetArgDisplayNames(name);
}
