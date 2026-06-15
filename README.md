# Inventory Service

A small inventory microservice built to practice backend engineering on the
**.NET 10 / C# / PostgreSQL** stack. The service tracks stock levels: it reserves
items for orders and releases them on cancellation.

The core focus of the project is **handling concurrent access to stock correctly** —
preventing the classic "two customers buy the last item" race condition.

## Tech stack

- **.NET 10** / C# 14
- **ASP.NET Core** Minimal API
- **Entity Framework Core** with the Npgsql provider
- **PostgreSQL** (run via Docker)
- **xUnit** for unit and integration tests

## Features

- CRUD for products (create, read, update, delete)
- Reserve stock for an order
- Release a reservation (order cancellation)
- Protection against over-reservation under concurrent load (optimistic concurrency)

## Architecture

The code is organized into layers to keep business logic independent of
infrastructure, which also keeps it easy to test:

```
Domain/            Business entities and rules (Product, reservation logic)
Infrastructure/    Database access (EF Core DbContext)
Endpoints/         HTTP endpoints (transport layer)
Contracts/         Request/response DTOs
tests/             Unit and integration tests
```

The reservation rules (`TryReserve`, `Release`) live inside the `Product` entity
itself ("rich domain model"), so the rules cannot be bypassed and can be unit-tested
without touching the database.

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Docker Desktop](https://www.docker.com/) (for PostgreSQL)
- EF Core CLI tool:
  ```bash
  dotnet tool install --global dotnet-ef
  ```

### Run

```bash
# 1. Start PostgreSQL
docker compose up -d

# 2. Create the database schema (first run only)
dotnet ef migrations add InitialCreate

# 3. Run the service (migrations are applied automatically on startup)
dotnet run --project WarehouseLeftoversWeb.csproj
```

The service prints its URL on startup (e.g. `http://localhost:5213`).

### Health checks

| Endpoint     | Description              |
|--------------|--------------------------|
| `/health`    | Service is alive         |
| `/health/db` | Database is reachable    |

## API

| Method | Route                          | Description                  |
|--------|--------------------------------|------------------------------|
| POST   | `/products`                    | Create a product             |
| GET    | `/products`                    | List all products            |
| GET    | `/products/{id}`               | Get a product by id          |
| PUT    | `/products/{id}`               | Update name / total quantity |
| DELETE | `/products/{id}`               | Delete a product             |
| POST   | `/products/{id}/reserve`       | Reserve stock                |
| POST   | `/products/{id}/release`       | Release a reservation        |

### Example: create and reserve

```http
POST /products
Content-Type: application/json

{ "sku": "SKU-001", "name": "Ground coffee 250g", "totalQuantity": 100 }
```

```http
POST /products/{id}/reserve
Content-Type: application/json

{ "quantity": 7 }
```

## Handling concurrency (the interesting part)

Reserving stock is a read-check-write sequence: read the product, check if enough
is available, then write the new reserved amount. Under concurrent requests for the
same item this is a **race condition** — several requests can read the same stale
value and all believe the item is available, overselling it.

My approach — **pessimistic locking** via `SELECT ... FOR UPDATE` — is
better suited for hot rows with frequent contention, where it avoids a storm of
retries by queueing requests instead.

## Testing

```bash
dotnet test
```

- **Unit tests** verify the reservation rules in `Product` in isolation, without a
  database — fast and deterministic.
- **Integration test** fires 100 concurrent reservation requests at the last item
  and asserts that exactly one succeeds, proving the race condition is handled.

## Possible improvements

- Containerize the service itself and run everything with a single `docker compose up`
- Publish a `ProductReserved` event (e.g. to Kafka) for an event-driven architecture
- Move secrets (DB password) out of `appsettings.json` into environment variables
