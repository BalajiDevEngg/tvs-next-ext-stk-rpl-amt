# Stock Replenishment Request System

Production line workers raise replenishment requests for their station. Requests go through an approval workflow, an external stock availability check runs in the background on submission, and approved requests are marked as fulfilled with the delivered quantities.

## Running the solution

Requires the .NET 10 SDK. No database installation is needed; data is held in an in-memory SQLite database and seeded on start-up.

```
dotnet build
dotnet test
```

Start the API and the UI in two terminals:

```
dotnet run --project src/StockReplenishment.Api
dotnet run --project src/StockReplenishment.Web
```

| | URL |
|---|---|
| UI | http://localhost:5200 |
| API | http://localhost:5100 |
| OpenAPI document | http://localhost:5100/openapi/v1.json |

Sample API calls are in `src/StockReplenishment.Api/StockReplenishment.Api.http`.

## Solution layout

| Project | Purpose |
|---|---|
| `src/StockReplenishment.Contracts` | DTOs and enums shared by the API and the UI |
| `src/StockReplenishment.Api` | Controller-based ASP.NET Core API, domain model, EF Core data access, background stock check |
| `src/StockReplenishment.Web` | Blazor (interactive server) UI built with MudBlazor, calls the API through a typed `HttpClient` |
| `tests/StockReplenishment.Api.Tests` | NUnit and NSubstitute tests for the domain, services, stock check, controller and error handling |

## Workflow

```
Draft -> Submitted -> Approved -> Fulfilled
             \-> Rejected
```

- Only draft requests can be edited or submitted.
- A request has one or more lines; each article can appear once per request.
- Submitting starts the stock availability check.
- A submitted request can be rejected at any time (a reason is required). It can only be approved once the stock check has completed.
- A failed stock check can be retried.
- Fulfilment needs a quantity for every line, between 0 and the requested quantity, with at least one line above 0.

## API

| Method | Route | Response |
|---|---|---|
| GET | `/api/stock-locations` | 200, all locations |
| GET | `/api/replenishment-requests?status=&priority=&locationId=&page=&pageSize=` | 200, paged list |
| GET | `/api/replenishment-requests/{id}` | 200, request with lines |
| POST | `/api/replenishment-requests` | 201, new draft with `Location` header |
| PUT | `/api/replenishment-requests/{id}` | 200, updated draft |
| POST | `/api/replenishment-requests/{id}/submit` | 202, stock check queued |
| POST | `/api/replenishment-requests/{id}/stock-check` | 202, failed check queued again |
| POST | `/api/replenishment-requests/{id}/approve` | 200 |
| POST | `/api/replenishment-requests/{id}/reject` | 200 |
| POST | `/api/replenishment-requests/{id}/fulfill` | 200 |

Errors are returned as problem details: 400 for validation errors, 404 for unknown requests, and 409 when an action is not allowed in the current state or the request was changed by someone else in the meantime.

## Design decisions

**Workflow rules in the domain model.** `ReplenishmentRequest` owns its state transitions and guards them. Services load, call the domain method and save; controllers only map HTTP to service calls.

**Slow external stock check.** Submitting saves the request with a `Pending` stock check, places the request id on an in-process queue (`System.Threading.Channels`) and returns `202 Accepted` straight away. A hosted `BackgroundService` processes the queue with limited parallelism, applies a timeout, and records the result (`Available`, `PartiallyAvailable`, `Unavailable` or `Failed`) with the available quantity per line. The client learns the result by polling `GET /api/replenishment-requests/{id}`; the UI does this every two seconds while the check is pending and shows a notification when it finishes. Checks still pending at start-up are queued again.

**Simulated stock service.** `SimulatedStockAvailabilityService` waits a random 3 to 8 seconds and fails about 10% of the time so the failure and retry path can be seen. Delays, failure rate, timeout and parallelism are configurable under `StockCheck` in `appsettings.json`.

**Data model.** EF Core with SQLite in-memory, so foreign keys and unique indexes are enforced (unique location code, unique article per request). Enums are stored as text. A `Version` column is used as an optimistic concurrency token so two reviewers acting on the same request cannot overwrite each other.

**Validation.** Input shape is validated with data annotations on the shared contracts, which the UI also uses for form validation. Rules that need the current state or the database are enforced by the domain and the service.

## Possible next steps

- Authentication with worker and reviewer roles instead of free-text names.
- A durable message queue or outbox for stock checks, and push notifications (SignalR) instead of polling.
- A persistent database with migrations.
