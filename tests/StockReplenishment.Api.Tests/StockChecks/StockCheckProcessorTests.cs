using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using NSubstitute.ExceptionExtensions;
using StockReplenishment.Api.Data;
using StockReplenishment.Api.Domain;
using StockReplenishment.Api.StockChecks;
using StockReplenishment.Contracts;

namespace StockReplenishment.Api.Tests.StockChecks;

[TestFixture]
public sealed class StockCheckProcessorTests
{
    private TestDatabase _database = null!;
    private ReplenishmentDbContext _db = null!;
    private IStockAvailabilityService _stockService = null!;
    private StockCheckOptions _options = null!;
    private StockCheckProcessor _processor = null!;

    [SetUp]
    public void SetUp()
    {
        _database = new TestDatabase();
        _db = _database.CreateContext();
        _stockService = Substitute.For<IStockAvailabilityService>();
        _options = new StockCheckOptions { Timeout = TimeSpan.FromSeconds(5) };

        _processor = new StockCheckProcessor(
            _db,
            _stockService,
            TestData.FixedTimeProvider(),
            Options.Create(_options),
            NullLogger<StockCheckProcessor>.Instance);
    }

    [TearDown]
    public void TearDown()
    {
        _db.Dispose();
        _database.Dispose();
    }

    [Test]
    public async Task ProcessAsync_ServiceReturnsQuantities_CompletesCheck()
    {
        var requestId = await AddRequestAsync(TestData.SubmittedRequest());
        _stockService
            .GetAvailableQuantitiesAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(new Dictionary<string, decimal> { ["BOLT-M8"] = 100, ["NUT-M8"] = 5 });

        await _processor.ProcessAsync(requestId, CancellationToken.None);

        var request = await LoadAsync(requestId);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(request.StockCheckStatus, Is.EqualTo(StockCheckStatus.PartiallyAvailable));
            Assert.That(request.StockCheckCompletedAtUtc, Is.EqualTo(TestData.Now));
            Assert.That(request.Lines.Single(l => l.ArticleNumber == "NUT-M8").AvailableQuantity, Is.EqualTo(5));
        }

        await _stockService.Received(1).GetAvailableQuantitiesAsync(
            Arg.Is<IReadOnlyCollection<string>>(articles => articles.Order().SequenceEqual(new[] { "BOLT-M8", "NUT-M8" })),
            Arg.Any<CancellationToken>());
    }

    [Test]
    public async Task ProcessAsync_ServiceFails_MarksCheckFailed()
    {
        var requestId = await AddRequestAsync(TestData.SubmittedRequest());
        _stockService
            .GetAvailableQuantitiesAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .ThrowsAsync(new StockServiceUnavailableException("Service down"));

        await _processor.ProcessAsync(requestId, CancellationToken.None);

        var request = await LoadAsync(requestId);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(request.StockCheckStatus, Is.EqualTo(StockCheckStatus.Failed));
            Assert.That(request.StockCheckError, Is.EqualTo("The stock service is currently unavailable."));
        }
    }

    [Test]
    public async Task ProcessAsync_ServiceTimesOut_MarksCheckFailed()
    {
        var requestId = await AddRequestAsync(TestData.SubmittedRequest());
        _options.Timeout = TimeSpan.FromMilliseconds(50);
        _stockService
            .GetAvailableQuantitiesAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(call => WaitUntilCancelledAsync(call.Arg<CancellationToken>()));

        await _processor.ProcessAsync(requestId, CancellationToken.None);

        var request = await LoadAsync(requestId);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(request.StockCheckStatus, Is.EqualTo(StockCheckStatus.Failed));
            Assert.That(request.StockCheckError, Is.EqualTo("The stock service did not respond in time."));
        }
    }

    [Test]
    public async Task ProcessAsync_CheckNotPending_DoesNotCallStockService()
    {
        var requestId = await AddRequestAsync(TestData.CheckedRequest());

        await _processor.ProcessAsync(requestId, CancellationToken.None);

        await _stockService.DidNotReceiveWithAnyArgs().GetAvailableQuantitiesAsync(default!, default);
    }

    [Test]
    public async Task ProcessAsync_RequestRejectedDuringCheck_KeepsRejectionAndRecordsResult()
    {
        var requestId = await AddRequestAsync(TestData.SubmittedRequest());
        _stockService
            .GetAvailableQuantitiesAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(_ => RejectThenReturnStockAsync(requestId));

        await _processor.ProcessAsync(requestId, CancellationToken.None);

        var request = await LoadAsync(requestId);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(request.Status, Is.EqualTo(RequestStatus.Rejected));
            Assert.That(request.StockCheckStatus, Is.EqualTo(StockCheckStatus.Available));
        }
    }

    private async Task<int> AddRequestAsync(ReplenishmentRequest request)
    {
        _db.ReplenishmentRequests.Add(request);
        await _db.SaveChangesAsync();
        _db.ChangeTracker.Clear();
        return request.Id;
    }

    private async Task<ReplenishmentRequest> LoadAsync(int requestId)
    {
        await using var db = _database.CreateContext();
        return await db.ReplenishmentRequests.Include(r => r.Lines).SingleAsync(r => r.Id == requestId);
    }

    private async Task<IReadOnlyDictionary<string, decimal>> RejectThenReturnStockAsync(int requestId)
    {
        await using (var db = _database.CreateContext())
        {
            var request = await db.ReplenishmentRequests.SingleAsync(r => r.Id == requestId);
            request.Reject("V. Saravanan", "No longer needed", TestData.Now);
            await db.SaveChangesAsync();
        }

        return new Dictionary<string, decimal> { ["BOLT-M8"] = 100, ["NUT-M8"] = 100 };
    }

    private static async Task<IReadOnlyDictionary<string, decimal>> WaitUntilCancelledAsync(CancellationToken cancellationToken)
    {
        await Task.Delay(TimeSpan.FromMinutes(1), cancellationToken);
        return new Dictionary<string, decimal>();
    }
}
