# Arngren Platform - Legacy Modernisation

A rebuild of the Arngren legacy commerce system as a set of independently deployable
.NET microservices behind an API gateway, communicating over a message broker.

Built for **Visual Studio 2026** / **.NET 10**, with **SQL Server LocalDB** and **RabbitMQ**.

---

## Architecture

```
                        ┌─────────────────────────┐
   browser / client ───▶│  Arngren.Gateway :5000  │  YARP reverse proxy
                        │  JWT · rate limit · CORS│  single ingress point
                        └────────────┬────────────┘
             ┌───────────────┬───────┴───────┬────────────────┐
             ▼               ▼               ▼                ▼
      ┌────────────┐  ┌────────────┐  ┌────────────┐  ┌────────────┐
      │  Identity  │  │  Catalog   │  │ Inventory  │  │  Ordering  │
      │   :5001    │  │   :5002    │  │   :5003    │  │   :5004    │
      └─────┬──────┘  └─────┬──────┘  └─────┬──────┘  └─────┬──────┘
            │               │               │               │
      ┌─────▼─────┐   ┌─────▼─────┐   ┌─────▼─────┐   ┌─────▼─────┐
      │ Arngren.  │   │ Arngren.  │   │ Arngren.  │   │ Arngren.  │
      │ Identity  │   │ Catalog   │   │ Inventory │   │ Ordering  │
      │ (LocalDB) │   │ (LocalDB) │   │ (LocalDB) │   │ (LocalDB) │
      └───────────┘   └───────────┘   └───────────┘   └───────────┘
            │               │               │               │
            └───────────────┴───────┬───────┴───────────────┘
                                    ▼
                    ┌───────────────────────────────┐
                    │  RabbitMQ topic exchange      │
                    │  "arngren.events"             │
                    │  one durable queue per service│
                    └───────────────────────────────┘
```

**Database per service.** No service reads another's tables. The only coupling is the
integration-event contract in `Arngren.BuildingBlocks.Contracts`.

### Projects

| Project | Role |
|---|---|
| `Arngren.Gateway` | YARP reverse proxy, edge auth, edge rate limiting, active health checks |
| `Arngren.Identity.Api` | Registration, sign-in, roles, JWT issuance, lockout |
| `Arngren.Catalog.Api` | Products, categories, pricing |
| `Arngren.Inventory.Api` | Stock positions, reservations, movement audit trail |
| `Arngren.Ordering.Api` | Order lifecycle, saga coordination |
| `…BuildingBlocks.Contracts` | Integration event contracts shared across services |
| `…BuildingBlocks.Messaging` | `IEventBus`, RabbitMQ transport, subscription dispatch |
| `…BuildingBlocks.Common` | Cross-cutting: auth, Swagger, problem details, paging, correlation IDs |
| `Arngren.UnitTests` | Domain invariant and security tests (xUnit) |
| `arngren-web` | React + TypeScript front end (see `src/Web/arngren-web`) |

---

## Running it

### 1. Prerequisites

- **Visual Studio 2026** with the ASP.NET and web development workload
- **SQL Server** — Express or LocalDB. The services ship pointed at `.\SQLEXPRESS`;
  run `.\set-database.ps1 -LocalDb` to use LocalDB instead
- **Docker Desktop** *(optional)* — only for RabbitMQ

### 2. Start the broker (optional but recommended)

```powershell
docker compose up -d
```

Management UI at <http://localhost:15672> (`guest` / `guest`).

Without a broker everything still starts. Publishes are logged and skipped, consumers
retry in the background, and the synchronous paths (catalog, stock lookups, placing an
order) all work — only the event-driven settlement of an order stays pending.

### 3. Open and run

1. Open `Arngren.sln` (or `Arngren.slnx`).
2. Restore happens on first build.
3. Right-click the solution → **Configure Startup Projects** → **Multiple startup
   projects** → set all five to **Start**. A ready-made `Arngren.slnLaunch` profile named
   *All services* is included, so it may already be selectable in the run dropdown.
4. Press **F5**.

Databases are created and seeded automatically on first run.

Outside Visual Studio: `.\run-all.ps1`.

### 4. Try it

Open `Arngren.http` in Visual Studio and click **Send request**, or go to
<http://localhost:5000> for a landing page linking every service's Swagger UI.

**Seeded accounts**

| Email | Password | Role |
|---|---|---|
| `admin@arngren.no` | `Admin!23` | Admin |
| `warehouse@arngren.no` | `Staff!23` | Staff |
| `customer@example.com` | `Customer!23` | Customer |

---

## Front end

A React + TypeScript client lives in `src/Web/arngren-web`. It is not part of the
.NET solution, so it neither affects the build nor needs the Node.js workload
installed in Visual Studio.

```bash
cd src/Web/arngren-web
npm install
npm run dev
```

Then open <http://localhost:5173> and sign in with `admin@arngren.no` / `Admin!23`.

The dev server proxies `/gw` to the gateway on port 5000, so the browser makes no
cross-origin requests. Start the backend first. Full details in the front end's
own README.

The order page is worth seeing: it polls a newly placed order and shows it settle
from `AwaitingStock` to `Confirmed` as Inventory replies, naming the integration
event behind each step.

---

## The event-driven flow

Placing an order is a **choreographed saga** — no distributed transaction, no
two-phase commit, no service blocking on another:

```
Ordering                 Inventory                Ordering
────────                 ─────────                ────────
POST /api/orders
  ├─ GET price from Catalog (sync — pricing must be authoritative)
  ├─ save order as AwaitingStock
  └─ publish OrderPlaced ────────▶ reserve stock
                                    ├─ success ─▶ StockReserved ────────▶ Confirm()
                                    └─ failure ─▶ StockReservationFailed ▶ Reject(reason)
```

The API returns **202 Accepted** immediately with the order in `AwaitingStock`; it
settles to `Confirmed` or `Rejected` moments later. Cancelling publishes
`OrderCancelled`, and Inventory releases the hold — the compensating action.

Product creation works the same way: Catalog publishes `ProductCreated`, and Inventory
opens its own stock record in response rather than being called directly.

**Events in the system**

| Event | Publisher | Consumer |
|---|---|---|
| `UserRegisteredIntegrationEvent` | Identity | — (extension point) |
| `ProductCreatedIntegrationEvent` | Catalog | Inventory |
| `ProductPriceChangedIntegrationEvent` | Catalog | — |
| `ProductDiscontinuedIntegrationEvent` | Catalog | — |
| `OrderPlacedIntegrationEvent` | Ordering | Inventory |
| `OrderCancelledIntegrationEvent` | Ordering | Inventory |
| `StockReservedIntegrationEvent` | Inventory | Ordering |
| `StockReservationFailedIntegrationEvent` | Inventory | Ordering |
| `LowStockDetectedIntegrationEvent` | Inventory | — (alerting hook) |

---

## Non-functional design

**Security**
- HS256 JWT bearer tokens validated at the gateway *and* at each service (defence in
  depth — a service is never reachable unauthenticated even if the gateway is bypassed)
- PBKDF2-HMAC-SHA256, 210 000 iterations, per-user salt, constant-time comparison
- Progressive account lockout after repeated failed sign-ins
- Uniform sign-in failure message — never reveals whether an account exists
- Role policies (`AdminOnly`, `StaffOrAdmin`) plus horizontal access control: a customer
  can only read their own orders
- Fixed-window rate limiting per client IP at the edge and per service
- Model validation on every write endpoint; error responses never leak stack traces

**Reliability**
- A broker outage degrades rather than fails: publishes are logged, consumers reconnect
- Durable exchange, durable queues, persistent messages, manual acknowledgement
- Poison messages are dead-lettered rather than requeued in a loop
- Handlers are idempotent — a redelivered `ProductCreated` won't duplicate stock, and a
  redelivered `StockReserved` won't re-confirm an order
- Active health checks from the gateway; `/health` on every service

**Maintainability & scale**
- Rich domain model: state transitions are guarded on the entity, so the same rules
  apply whether a change arrives via HTTP or a message
- Cross-cutting concerns centralised in `BuildingBlocks` — one place to change auth,
  logging or error shape across the fleet
- Correlation IDs propagated end to end for distributed tracing
- Services are stateless; each scales horizontally, and queues use the
  competing-consumer pattern so extra instances share the load
- Append-only stock movement ledger gives a full audit trail

---

## Tests

**Test → Run All Tests**, or:

```powershell
dotnet test Arngren.sln
```

Covers domain invariants (pricing rules, reservation arithmetic, order state machine,
double-sell prevention) and the password hashing implementation.

---

## Troubleshooting

**Restore fails on package versions** — you're probably not on .NET 10. Open
`Directory.Build.props` and change two lines; everything else follows:

```xml
<TargetFramework>net9.0</TargetFramework>
<MicrosoftVersion>9.0.0</MicrosoftVersion>
```

**Pointing at a different SQL Server** — each service owns its own database, so the
connection string lives in four separate `appsettings.json` files. The script rewrites
all four consistently:

```powershell
.\set-database.ps1                                   # local SQL Express (the default)
.\set-database.ps1 -Server "MACHINE\SQLEXPRESS"
.\set-database.ps1 -LocalDb                          # back to LocalDB
.\set-database.ps1 -Server "db01" -UserId sa -Password "..."
```

**"A network-related or instance-specific error occurred"** — the instance isn't
reachable. Confirm it first:

```powershell
sqlcmd -S ".\SQLEXPRESS" -Q "SELECT @@VERSION"
```

If that fails, check the `SQL Server (SQLEXPRESS)` service is running in `services.msc`.
For a named instance, also start `SQL Server Browser` and enable TCP/IP in SQL Server
Configuration Manager. For LocalDB instead, use `sqllocaldb info` and
`sqllocaldb start MSSQLLocalDB`.

**"CREATE DATABASE permission denied"** — the account running the service needs to be
able to create databases. Your own Windows login usually is on a local install; if not,
grant it the `dbcreator` role, or create the four empty databases by hand and let the
services build the tables.

**"Globalization Invariant Mode is not supported"** — something has set
`InvariantGlobalization` to `true`. SqlClient needs ICU for collation handling and
throws on every connection attempt. Keep the setting in `Directory.Build.props`
as `false`.

**A 500 or 503 from any endpoint** — run the service from Visual Studio and read its console window; the log entry carries the same correlation ID as the response. In Development the response body itself now includes the exception type, message and stack, so you rarely need the log at all. A 503 with "Database unavailable" means LocalDB is not reachable — see above.

**Events aren't being handled** — RabbitMQ isn't up. Run `docker compose up -d`, or set
`"EventBus:Provider": "InMemory"` in each `appsettings.json` to silence the retry logs
and run without cross-service events.

**Port already in use** — change `applicationUrl` in the relevant
`Properties/launchSettings.json`, and the matching destination address in the gateway's
`appsettings.json`.

**Reset the databases** — delete them and restart; they're recreated and reseeded:

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -Q "DROP DATABASE [Arngren.Identity]; DROP DATABASE [Arngren.Catalog]; DROP DATABASE [Arngren.Inventory]; DROP DATABASE [Arngren.Ordering];"
```

---

## Notes on scope

Schema creation uses `EnsureCreated` for a one-command start. A production build would
use EF Core migrations (`dotnet ef migrations add Initial` per service).

The publish path logs and continues on broker failure. Production would use a
transactional outbox so an event can never be lost between the database commit and the
broker acknowledgement — the hook for that sits in `RabbitMqEventBus.PublishAsync`.
