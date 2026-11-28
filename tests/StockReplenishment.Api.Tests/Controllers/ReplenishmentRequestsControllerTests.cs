using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using StockReplenishment.Api.Controllers;
using StockReplenishment.Api.Services;
using StockReplenishment.Contracts;

namespace StockReplenishment.Api.Tests.Controllers;

[TestFixture]
public sealed class ReplenishmentRequestsControllerTests
{
    private IReplenishmentRequestService _service = null!;
    private ReplenishmentRequestsController _controller = null!;

    [SetUp]
    public void SetUp()
    {
        _service = Substitute.For<IReplenishmentRequestService>();
        _controller = new ReplenishmentRequestsController(_service);
    }

    [Test]
    public async Task Create_ReturnsCreatedWithLocationOfNewRequest()
    {
        var request = TestData.DraftRequest().ToDto();
        var draft = TestData.Draft(locationId: 1);
        _service.CreateAsync(draft, Arg.Any<CancellationToken>()).Returns(request);

        var result = await _controller.Create(draft, CancellationToken.None);

        var created = result.Result as CreatedAtActionResult;
        Assert.That(created, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(created!.ActionName, Is.EqualTo(nameof(ReplenishmentRequestsController.GetById)));
            Assert.That(created.RouteValues?["id"], Is.EqualTo(request.Id));
            Assert.That(created.Value, Is.SameAs(request));
        }
    }

    [Test]
    public async Task Submit_ReturnsAcceptedWithLocationToPoll()
    {
        var request = TestData.SubmittedRequest().ToDto();
        _service.SubmitAsync(7, Arg.Any<CancellationToken>()).Returns(request);

        var result = await _controller.Submit(7, CancellationToken.None);

        var accepted = result.Result as AcceptedAtActionResult;
        Assert.That(accepted, Is.Not.Null);
        using (Assert.EnterMultipleScope())
        {
            Assert.That(accepted!.StatusCode, Is.EqualTo(StatusCodes.Status202Accepted));
            Assert.That(accepted.ActionName, Is.EqualTo(nameof(ReplenishmentRequestsController.GetById)));
            Assert.That(accepted.RouteValues?["id"], Is.EqualTo(7));
        }
    }

    [Test]
    public async Task GetPage_PassesQueryToService()
    {
        var query = new ReplenishmentRequestQuery { Status = RequestStatus.Submitted, Page = 2, PageSize = 5 };
        var page = new PagedResult<ReplenishmentRequestSummaryDto>([], 2, 5, 0);
        _service.GetPageAsync(query, Arg.Any<CancellationToken>()).Returns(page);

        var result = await _controller.GetPage(query, CancellationToken.None);

        Assert.That(result, Is.SameAs(page));
    }
}
