using System.Globalization;
using Microsoft.AspNetCore.WebUtilities;
using StockReplenishment.Contracts;

namespace StockReplenishment.Web.Api;

public sealed class ReplenishmentApiClient(HttpClient httpClient)
{
    private const string LocationsPath = "api/stock-locations";
    private const string RequestsPath = "api/replenishment-requests";
    private const string ProblemJsonMediaType = "application/problem+json";

    public Task<IReadOnlyList<StockLocationDto>> GetLocationsAsync(CancellationToken cancellationToken = default) =>
        SendAsync<IReadOnlyList<StockLocationDto>>(HttpMethod.Get, LocationsPath, null, cancellationToken);

    public Task<PagedResult<ReplenishmentRequestSummaryDto>> GetRequestsAsync(
        ReplenishmentRequestQuery query,
        CancellationToken cancellationToken = default) =>
        SendAsync<PagedResult<ReplenishmentRequestSummaryDto>>(HttpMethod.Get, BuildListUri(query), null, cancellationToken);

    public Task<ReplenishmentRequestDto> GetRequestAsync(int id, CancellationToken cancellationToken = default) =>
        SendAsync<ReplenishmentRequestDto>(HttpMethod.Get, $"{RequestsPath}/{id}", null, cancellationToken);

    public Task<ReplenishmentRequestDto> CreateRequestAsync(RequestDraftDto draft, CancellationToken cancellationToken = default) =>
        SendAsync<ReplenishmentRequestDto>(HttpMethod.Post, RequestsPath, JsonContent.Create(draft), cancellationToken);

    public Task<ReplenishmentRequestDto> UpdateRequestAsync(int id, RequestDraftDto draft, CancellationToken cancellationToken = default) =>
        SendAsync<ReplenishmentRequestDto>(HttpMethod.Put, $"{RequestsPath}/{id}", JsonContent.Create(draft), cancellationToken);

    public Task<ReplenishmentRequestDto> SubmitRequestAsync(int id, CancellationToken cancellationToken = default) =>
        SendAsync<ReplenishmentRequestDto>(HttpMethod.Post, $"{RequestsPath}/{id}/submit", null, cancellationToken);

    public Task<ReplenishmentRequestDto> RetryStockCheckAsync(int id, CancellationToken cancellationToken = default) =>
        SendAsync<ReplenishmentRequestDto>(HttpMethod.Post, $"{RequestsPath}/{id}/stock-check", null, cancellationToken);

    public Task<ReplenishmentRequestDto> ApproveRequestAsync(int id, ApproveRequestDto approval, CancellationToken cancellationToken = default) =>
        SendAsync<ReplenishmentRequestDto>(HttpMethod.Post, $"{RequestsPath}/{id}/approve", JsonContent.Create(approval), cancellationToken);

    public Task<ReplenishmentRequestDto> RejectRequestAsync(int id, RejectRequestDto rejection, CancellationToken cancellationToken = default) =>
        SendAsync<ReplenishmentRequestDto>(HttpMethod.Post, $"{RequestsPath}/{id}/reject", JsonContent.Create(rejection), cancellationToken);

    public Task<ReplenishmentRequestDto> FulfillRequestAsync(int id, FulfillRequestDto fulfilment, CancellationToken cancellationToken = default) =>
        SendAsync<ReplenishmentRequestDto>(HttpMethod.Post, $"{RequestsPath}/{id}/fulfill", JsonContent.Create(fulfilment), cancellationToken);

    private async Task<T> SendAsync<T>(HttpMethod method, string uri, HttpContent? content, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, uri) { Content = content };
        using var response = await SendCoreAsync(request, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw await CreateExceptionAsync(response, cancellationToken);
        }

        return await response.Content.ReadFromJsonAsync<T>(cancellationToken)
            ?? throw new ApiException("The API returned an empty response.", response.StatusCode);
    }

    private async Task<HttpResponseMessage> SendCoreAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        try
        {
            return await httpClient.SendAsync(request, cancellationToken);
        }
        catch (HttpRequestException exception)
        {
            throw new ApiException("The replenishment API could not be reached. Check that it is running.", innerException: exception);
        }
    }

    private static async Task<ApiException> CreateExceptionAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        var problem = response.Content.Headers.ContentType?.MediaType == ProblemJsonMediaType
            ? await response.Content.ReadFromJsonAsync<HttpValidationProblemDetails>(cancellationToken)
            : null;

        var errors = problem?.Errors.Values.SelectMany(messages => messages).ToList() ?? [];
        var message = errors.Count > 0
            ? string.Join(" ", errors)
            : problem?.Detail ?? problem?.Title ?? $"The API returned {(int)response.StatusCode} ({response.ReasonPhrase}).";

        return new ApiException(message, response.StatusCode);
    }

    private static string BuildListUri(ReplenishmentRequestQuery query) =>
        QueryHelpers.AddQueryString(RequestsPath, new Dictionary<string, string?>
        {
            ["status"] = query.Status?.ToString(),
            ["priority"] = query.Priority?.ToString(),
            ["locationId"] = query.LocationId?.ToString(CultureInfo.InvariantCulture),
            ["page"] = query.Page.ToString(CultureInfo.InvariantCulture),
            ["pageSize"] = query.PageSize.ToString(CultureInfo.InvariantCulture)
        });
}
