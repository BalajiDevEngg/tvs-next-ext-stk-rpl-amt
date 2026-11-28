using Microsoft.EntityFrameworkCore;
using StockReplenishment.Api.Data;
using StockReplenishment.Api.Domain;
using StockReplenishment.Api.Services;
using StockReplenishment.Api.StockChecks;
using StockReplenishment.Contracts;

namespace StockReplenishment.Api.Tests.Services;

[TestFixture]
public sealed class ReplenishmentRequestServiceTests
{
    private TestDatabase _database = null!;
    private ReplenishmentDbContext _db = null!;
    private IStockCheckQueue _queue = null!;
    private ReplenishmentRequestService _service = null!;
    private StockLocation _location = null!;

    [SetUp]
    public async Task SetUp()
    {
        _database = new TestDatabase();
        _db = _database.CreateContext();
        _location = TestData.Location();
        _db.StockLocations.Add(_location);
        await _db.SaveChangesAsync();

        _queue = Substitute.For<IStockCheckQueue>();
        _service = CreateService(_db);
    }

    [TearDown]
    public void TearDown()
    {
        _db.Dispose();
        _database.Dispose();
    }

    [Test]
    public async Task CreateAsync_ValidDraft_PersistsDraftWithLines()
    {
        var created = await _service.CreateAsync(TestData.Draft(_location.Id), CancellationToken.None);

        await using var verifyDb = _database.CreateContext();
        var stored = await verifyDb.ReplenishmentRequests.Include(r => r.Lines).SingleAsync(r => r.Id == created.Id);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(created.Status, Is.EqualTo(RequestStatus.Draft));
            Assert.That(created.Location.Code, Is.EqualTo(_location.Code));
            Assert.That(stored.Priority, Is.EqualTo(RequestPriority.Urgent));
            Assert.That(stored.Lines.Select(l => l.ArticleNumber), Is.EquivalentTo(new[] { "BOLT-M8", "NUT-M8" }));
        }
    }

    [Test]
    public void CreateAsync_UnknownLocation_ThrowsValidationException()
    {
        var draft = TestData.Draft(locationId: 999);

        var exception = Assert.ThrowsAsync<DomainValidationException>(() => _service.CreateAsync(draft, CancellationToken.None));

        Assert.That(exception?.Field, Is.EqualTo(nameof(RequestDraftDto.LocationId)));
    }

    [Test]
    public void GetAsync_UnknownId_ThrowsNotFound()
    {
        Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(999, CancellationToken.None));
    }

    [Test]
    public async Task UpdateAsync_Draft_ReplacesLines()
    {
        var created = await _service.CreateAsync(TestData.Draft(_location.Id), CancellationToken.None);
        var update = TestData.Draft(_location.Id);
        update.Lines =
        [
            new RequestLineDraftDto { ArticleNumber = "BOLT-M8", Description = "Hex bolt M8", Quantity = 30 },
            new RequestLineDraftDto { ArticleNumber = "WASH-M8", Description = "Washer M8", Quantity = 30 }
        ];

        var updated = await _service.UpdateAsync(created.Id, update, CancellationToken.None);

        Assert.That(
            updated.Lines.Select(l => (l.ArticleNumber, l.RequestedQuantity)),
            Is.EquivalentTo(new[] { ("BOLT-M8", 30m), ("WASH-M8", 30m) }));
    }

    [Test]
    public async Task SubmitAsync_Draft_QueuesStockCheck()
    {
        var created = await _service.CreateAsync(TestData.Draft(_location.Id), CancellationToken.None);

        var submitted = await _service.SubmitAsync(created.Id, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(submitted.Status, Is.EqualTo(RequestStatus.Submitted));
            Assert.That(submitted.StockCheckStatus, Is.EqualTo(StockCheckStatus.Pending));
        }

        _queue.Received(1).Enqueue(created.Id);
    }

    [Test]
    public async Task SubmitAsync_AlreadySubmitted_ThrowsAndDoesNotQueue()
    {
        var created = await _service.CreateAsync(TestData.Draft(_location.Id), CancellationToken.None);
        await _service.SubmitAsync(created.Id, CancellationToken.None);
        _queue.ClearReceivedCalls();

        Assert.ThrowsAsync<InvalidRequestStateException>(() => _service.SubmitAsync(created.Id, CancellationToken.None));

        _queue.DidNotReceiveWithAnyArgs().Enqueue(default);
    }

    [Test]
    public async Task GetPageAsync_StatusAndLocationFilter_ReturnsRequestedPage()
    {
        var otherLocation = TestData.Location("WLD-01");
        _db.StockLocations.Add(otherLocation);
        _db.ReplenishmentRequests.AddRange(
            TestData.SubmittedRequest(_location),
            TestData.SubmittedRequest(_location),
            TestData.SubmittedRequest(_location),
            TestData.DraftRequest(_location),
            TestData.SubmittedRequest(otherLocation));
        await _db.SaveChangesAsync();

        var query = new ReplenishmentRequestQuery
        {
            Status = RequestStatus.Submitted,
            LocationId = _location.Id,
            Page = 2,
            PageSize = 2
        };

        var page = await _service.GetPageAsync(query, CancellationToken.None);

        using (Assert.EnterMultipleScope())
        {
            Assert.That(page.TotalCount, Is.EqualTo(3));
            Assert.That(page.Items, Has.Count.EqualTo(1));
            Assert.That(page.Items[0].Status, Is.EqualTo(RequestStatus.Submitted));
            Assert.That(page.Items[0].LocationCode, Is.EqualTo(_location.Code));
            Assert.That(page.Items[0].LineCount, Is.EqualTo(2));
        }
    }

    [Test]
    public async Task ApproveAsync_RequestChangedByAnotherUser_ThrowsConcurrencyException()
    {
        var request = TestData.CheckedRequest(_location);
        _db.ReplenishmentRequests.Add(request);
        await _db.SaveChangesAsync();

        await using (var otherDb = _database.CreateContext())
        {
            var rejection = new RejectRequestDto { ReviewedBy = "V. Saravanan", Reason = "Duplicate request" };
            await CreateService(otherDb).RejectAsync(request.Id, rejection, CancellationToken.None);
        }

        var approval = new ApproveRequestDto { ReviewedBy = "S. Lakshmi" };

        Assert.ThrowsAsync<DbUpdateConcurrencyException>(() =>
            _service.ApproveAsync(request.Id, approval, CancellationToken.None));
    }

    private ReplenishmentRequestService CreateService(ReplenishmentDbContext db) =>
        new(db, _queue, TestData.FixedTimeProvider());
}
