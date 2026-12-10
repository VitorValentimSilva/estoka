# Estoka — inventory and sales management for small businesses

**English** | [Português](README.pt-BR.md)

> **Fictional portfolio project.** The company, customers, products and orders in the demo are made up.

[![CI](https://github.com/VitorValentimSilva/estoka/actions/workflows/ci.yml/badge.svg)](https://github.com/VitorValentimSilva/estoka/actions/workflows/ci.yml) ![.NET 10](https://img.shields.io/badge/.NET-10-512BD4) ![Blazor](https://img.shields.io/badge/Blazor-Interactive%20Server-5C2D91) ![EF Core](https://img.shields.io/badge/EF%20Core-10-0F766E) ![PostgreSQL](https://img.shields.io/badge/PostgreSQL-18-336791) ![Tests](https://img.shields.io/badge/tests-123%20%2B%20E2E-16A34A)

**Demo:** https://estoka-bbzi.onrender.com · users `admin@estoka.app`, `gerente@estoka.app`, `vendedor@estoka.app` — password `Demo@1234` (free tier: the first visit after inactivity can take ~50 s)
**API:** https://estoka-bbzi.onrender.com/scalar · demo key `estoka-demo-key`

## What it is

**Estoka** is a production-style inventory and sales back office for small businesses: products, customers and suppliers, stock control through movements, sales orders that deduct stock automatically, a dashboard, reports with export and a full audit trail. The user interface is in Brazilian Portuguese.

The demo is set up for a *fictional* wholesale distributor, **Distribuidora Bom Preço (Campinas, Brazil)**, with ~120 products, 60 customers (valid generated CPF/CNPJ) and ~260 orders from the last 90 days. The data is recreated every day at 4am (Brasília time).

- **Stack:** .NET 10, Blazor Web App (Interactive Server) + MudBlazor, EF Core 10 + PostgreSQL, ASP.NET Core Identity, Minimal APIs with native OpenAPI + Scalar, QuestPDF, ClosedXML, Docker.
- **Architecture:** lean Clean Architecture (Domain / Application / Infrastructure / Web), business rules in the domain, authorization enforced in the services (not only in the UI).
- **Highlights:** stock can never go negative; confirming an order writes stock movements in one transaction; **optimistic concurrency** with PostgreSQL `xmin` (two users racing for the last unit → only one wins, with a friendly message); automatic **audit trail** (before/after JSON) via an EF Core interceptor; soft delete with global query filters; role-based access (Admin / Manager / Salesperson — salespeople never see cost or margin); daily-reset demo data.
- **Barcode scanning:** GTIN/EAN-13 per product, USB scanners and phone camera (native BarcodeDetector with a self-hosted ZXing fallback) in sales orders and stock entries — covered by an end-to-end test that feeds a generated EAN-13 video to Chrome as a fake camera.
- **Quality and ops:** 123 unit + integration tests against a real PostgreSQL (WebApplicationFactory) plus a Playwright end-to-end flow, all running in GitHub Actions (with coverage and a vulnerable-package gate). OpenTelemetry traces/metrics (OTLP), rate limiting, CSP/HSTS security headers, a non-root multi-stage Dockerfile, docker-compose and a Render blueprint.

## Screenshots

| Dashboard | Dashboard (dark theme) |
|---|---|
| ![Dashboard](docs/screenshots/dashboard-desktop.png) | ![Dark dashboard](docs/screenshots/dashboard-desktop-escuro.png) |

| Products | Order |
|---|---|
| ![Products](docs/screenshots/produtos-desktop.png) | ![Order](docs/screenshots/pedido-desktop.png) |

| ABC curve | Audit (before/after) |
|---|---|
| ![ABC curve](docs/screenshots/relatorio-curva-abc-desktop.png) | ![Audit](docs/screenshots/auditoria-desktop.png) |

| Login (demo access) | Stock | API (Scalar) |
|---|---|---|
| ![Login](docs/screenshots/login-desktop.png) | ![Stock](docs/screenshots/estoque-desktop.png) | ![API](docs/screenshots/api-scalar-desktop.png) |

**Mobile (390px):**

| Login | Dashboard | Dark dashboard | Products | Order | ABC curve |
|---|---|---|---|---|---|
| ![](docs/screenshots/login-mobile.png) | ![](docs/screenshots/dashboard-mobile.png) | ![](docs/screenshots/dashboard-mobile-escuro.png) | ![](docs/screenshots/produtos-mobile.png) | ![](docs/screenshots/pedido-mobile.png) | ![](docs/screenshots/relatorio-curva-abc-mobile.png) |

## Features by role

| Feature | Admin | Manager | Salesperson |
|---|:-:|:-:|:-:|
| Dashboard (revenue, orders, average ticket, charts, alerts) | ✅ | ✅ | ✅ |
| Products — look up price and stock | ✅ | ✅ | ✅ |
| Products — **see cost and margin** | ✅ | ✅ | ❌ |
| Products, categories and suppliers — create/edit/delete | ✅ | ✅ | ❌ |
| Customers — CRUD (validated CPF/CNPJ, input masks) | ✅ | ✅ | ✅ |
| Orders — create, confirm, invoice, deliver, cancel, PDF | ✅ | ✅ | ✅ (cannot change the list price) |
| Discount above 10% of the gross amount | ✅ | ✅ | ❌ |
| Barcode scanner (USB or camera) on the order | ✅ | ✅ | ✅ |
| Stock — view movements | ✅ | ✅ | ✅ |
| Stock — register stock-in and inventory adjustment | ✅ | ✅ | ❌ |
| Reports (sales, ABC curve, stock position) + Excel/PDF | ✅ | ✅ | ❌ |
| Audit (who changed what, before/after) | ✅ | ✅ | ❌ |
| Users (create, change role, deactivate) | ✅ | ❌ | ❌ |

Permissions live in a single matrix (`RolePermissions`) used **both** by the UI/route policies **and** by the services — a Salesperson calling a service directly gets a `ForbiddenException`, and the product DTO arrives without cost/margin.

## Architecture

```mermaid
flowchart TB
    subgraph Web["Estoka.Web — Blazor Interactive Server + Minimal APIs"]
        UI["MudBlazor pages<br/>(AuthorizeView, policies)"]
        API["/api/v1 (API key)<br/>OpenAPI + Scalar"]
        DOCS["PDF/Excel downloads"]
    end
    subgraph App["Estoka.Application — use cases"]
        SVC["Services (ProductService, SalesOrderService...)<br/>DTOs · FluentValidation · authorization"]
        PORTS["Ports: IAppDbContext, ICurrentUser,<br/>IReportExporter, IUserAdminService"]
    end
    subgraph Dom["Estoka.Domain — business rules"]
        ENT["Product · StockMovement · SalesOrder<br/>Customer · Category · Supplier · AuditLog"]
    end
    subgraph Infra["Estoka.Infrastructure"]
        EF["AppDbContext (EF Core + Npgsql)<br/>configurations · migrations · audit interceptor"]
        ID["ASP.NET Core Identity"]
        EXP["QuestPDF · ClosedXML"]
        SEED["Demo seed + daily reset"]
    end
    DB[(PostgreSQL)]

    UI --> SVC
    API --> SVC
    DOCS --> SVC
    SVC --> ENT
    SVC --> PORTS
    Infra -. implements .-> PORTS
    EF --> DB
    ID --> DB
```

```
src/
  Estoka.Domain/          entities, enums, rules (stock, order flow), CPF/CNPJ
  Estoka.Application/     use-case services, DTOs, validators, permissions, ports
  Estoka.Infrastructure/  EF Core, migrations, interceptor, Identity, seed, PDF/Excel
  Estoka.Web/             Blazor (pages/components), minimal API, authentication, Program.cs
tests/
  Estoka.UnitTests/         domain, validations, connection string, reset schedule
  Estoka.IntegrationTests/  WebApplicationFactory + real PostgreSQL
  e2e/                      Playwright: salesperson flow, barcode scanner and screenshots
```

## Technical decisions

**Optimistic concurrency with `xmin`.** `Product` and `SalesOrder` use PostgreSQL's `xmin` system column as the concurrency token (`IsRowVersion()`), with no extra column. Confirming an order runs in a transaction: it loads the order and products, generates the **SAIDA** (stock-out) movements and saves. If another order touched the same product in the meantime, `UPDATE ... WHERE xmin = @old` affects no rows → `DbUpdateConcurrencyException` → the service redoes the operation from scratch with fresh data (up to 3 attempts). If the stock is no longer enough, the domain rule answers with *"Estoque insuficiente para..."*. The integration test fires two simultaneous orders for the last item: exactly one is confirmed. There is also a `CHECK (current_stock >= 0)` in the database as the last line of defense.

**Stock = sum of the movements.** The balance only changes through `Product.RegisterMovement(...)`, which validates and returns the entry (with a *signed* quantity and the balance after). So stock is always auditable — and a test guarantees that `current_stock == SUM(stock_movements.quantity)` for every product.

**Auditing through an EF Core interceptor.** A `SaveChangesInterceptor` fills in `CreatedAt/By` and `UpdatedAt/By`, turns deletes into *soft deletes* and writes an `AuditLog` with the **before/after** values (changed fields only, as `jsonb`) — in the same transaction as `SaveChanges`. No service has to remember to audit; the Audit screen shows the diff.

**No generic repository.** `DbContext` already is a Unit of Work + Repository. A generic `IRepository<T>` on top of it hides features (projections, `Include`, `ILike`, `ExecuteUpdate`), duplicates abstractions and hurts performance. The services use `IAppDbContext` (an interface exposing the `DbSet`s) — testable and explicit. The Application layer depends on the PostgreSQL provider (search with `ILIKE` + trigram indexes) on purpose: the product is PostgreSQL-first.

**One `DbContext` per operation.** In Blazor Server the DI scope lives for the whole circuit; a long-lived `DbContext` becomes a stale cache and does not support concurrent operations. The services ask `IAppDbContextFactory` for a fresh context on each operation (a *scoped* factory, so the interceptor sees the logged-in user).

**Interactive Server.** For an internal dashboard, Blazor Server delivers a rich UI with C# end to end, without duplicating contracts in an API for the front end, and with the code and the sensitive data (costs!) staying on the server. Trade-offs: a SignalR connection per user and latency sensitivity — acceptable for a back office. The login page is static SSR (cookie + antiforgery), with no circuit.

**Current user in the circuit.** There is no `HttpContext` during the circuit; a `CircuitHandler` keeps `ICurrentUser` in sync with the `AuthenticationStateProvider` (which revalidates the session every minute — a deactivated user, or one whose role changed, loses access).

**Dates and money.** Dates in UTC (`timestamptz`) and shown in Brasília time; money as `numeric(18,2)`, quantities as `numeric(18,3)`, formatted for pt-BR.

**Security.** Besides authorization in the services: per-IP rate limits on login (10/min) and on the API (120/min) answering 429; Identity lockout per account; `Content-Security-Policy`, `HSTS`, `X-Content-Type-Options`, `Referrer-Policy` and `Permissions-Policy` headers; `HttpOnly`/`SameSite` cookie; antiforgery on login and logout; *open redirect* protection on the login return URL; constant-time API key comparison; `/health` without error details outside development; dependencies checked in CI (`dotnet list package --vulnerable`) and updated by Dependabot. On the public demo, the three demo accounts cannot be deactivated or have their role changed, and users created by visitors disappear on the daily reset.

**Observability (OpenTelemetry).** Traces for HTTP, PostgreSQL queries (Npgsql) and the critical use cases ("Confirm order", "Cancel order"); metrics for ASP.NET Core, the runtime and the business (`estoka.orders.confirmed`, `estoka.orders.revenue`, `estoka.orders.canceled`, `estoka.stock.movements`, `estoka.concurrency.retries`); structured logs. OTLP export turns on when `OTEL_EXPORTER_OTLP_ENDPOINT` is set (Grafana Cloud, Honeycomb, Jaeger or the local Aspire Dashboard).

**Barcodes.** Each product can have a GTIN (EAN-13, EAN-8, UPC-A or GTIN-14) validated by the GS1 check digit and unique in the catalog. USB scanners work as a keyboard (they type and send Enter): the "Bipar produto" field adds 1 unit to the order on every scan, or selects the product on stock-in/adjustment. On a phone, the camera button uses the native `BarcodeDetector` API when it exists and otherwise ZXing served locally (it respects the CSP and works on iPhone/Safari). The demo codes use GS1 prefix "20", reserved for internal use, so they never collide with real products.

**Migrations on startup.** The app applies migrations when it starts (`Database.MigrateAsync`) — handy for the demo and a single container. In a larger environment this becomes a step of the deploy pipeline (e.g. `dotnet ef migrations bundle`), with controlled approval and rollback.

## Running it

### Docker Compose (simplest)

```bash
docker compose up --build
```

Open http://localhost:8080 and log in with one of the demo users. The API is at http://localhost:8080/scalar (key `estoka-demo-key`).

### `dotnet run` (development)

Requirements: .NET 10 SDK and PostgreSQL 16+ (CI uses 18) with an `estoka` user/database (password `estoka`), or adjust `ConnectionStrings:Default`.

```bash
dotnet tool restore
```

```bash
dotnet run --project src/Estoka.Web
```

Migrations and demo data are applied on the first run.

Creating a new migration:

```bash
dotnet ef migrations add MigrationName -p src/Estoka.Infrastructure -s src/Estoka.Web -o Persistence/Migrations
```

## Environment variables

| Variable | Default | Description |
|---|---|---|
| `ConnectionStrings__Default` | `Host=localhost;Database=estoka;...` | .NET format **or** URI (`postgresql://user:pass@host/db?sslmode=require`) |
| `Database__RequireSsl` | `true` in Production | Forces `SSL Mode=Require` |
| `PORT` | — | HTTP port (Render sets it); without it, 8080 in the container |
| `Demo__Enabled` | `true` | Automatic seed, demo users, notice banner and daily reset |
| `Demo__ResetHour` | `4` | Hour (Brasília) of the daily demo reset |
| `Demo__Password` | `Demo@1234` | Password of the demo users |
| `Api__Key` | `estoka-demo-key` | Key accepted in the `X-Api-Key` header |
| `Api__ShowKeyInDocs` | `true` (demo) | Pre-fills the key in Scalar — use `false` when the key is secret |
| `RateLimiting__LoginPerMinute` / `__ApiPerMinute` | `10` / `120` | Per-IP limit on login and on the API |
| `OTEL_EXPORTER_OTLP_ENDPOINT` | — | Turns on OpenTelemetry export (traces, metrics and logs) |
| `OTEL_SERVICE_NAME` | `estoka` | Service name in the telemetry |
| `Branding__CompanyName` / `__CompanyCity` | Distribuidora Bom Preço / Campinas – SP | Company shown in the dashboard and the PDFs |
| `Branding__AuthorName` / `__AuthorUrl` / `__RepositoryUrl` | — | Footer "Fictional project made for a portfolio by..." |

## REST API

Base `/api/v1`, authentication by `X-Api-Key`, errors as **ProblemDetails** (RFC 9457), native OpenAPI at `/openapi/v1.json` and the **Scalar** UI at `/scalar`.

| Method | Route | Description |
|---|---|---|
| GET | `/products?search=&categoryId=&belowMinimum=&page=&pageSize=` | Active products (no cost) |
| GET | `/products/{id}` | Product detail |
| GET | `/products/barcode/{code}` | Product by barcode (404 if it does not exist, 422 if the check digit is invalid) |
| GET | `/stock/movements?productId=&type=&from=&to=` | Stock movements |
| GET | `/stock/low` | Products below the minimum |
| GET | `/customers?search=` | Customer search |
| GET | `/orders?status=&from=&to=&customerId=` | Orders |
| GET | `/orders/{id}` | Order with items |
| POST | `/orders` | Creates an order (draft); `"confirm": true` confirms it right away and deducts stock |
| POST | `/orders/{id}/confirm` · `/orders/{id}/cancel` | Order flow |

```bash
curl -X POST http://localhost:8080/api/v1/orders -H "X-Api-Key: estoka-demo-key" -H "Content-Type: application/json" -d '{"customerId":"<id>","paymentMethod":"Pix","items":[{"productId":"<id>","quantity":2}],"confirm":true}'
```

## Tests

```bash
dotnet test
```

- **Unit (61):** stock rules (never negative, balance = sum), order status flow and totals, CPF/CNPJ, URI connection string conversion, reset schedule, permissions matrix.
- **Integration (61, real PostgreSQL):** each run creates a temporary database, applies migrations and the seed, and drops it at the end. They cover: stock × movements consistency, **two simultaneous orders for the last item**, `xmin`, audit and soft delete, **a Salesperson trying to see cost** (service and HTTP), real login through the form, deactivated user, dashboard, PDF, exports, API (401/400/404/422/201), user management, discount limit, protected demo accounts, rate limiting (429), security headers, business metrics and barcodes (lookup, uniqueness, API, demo fill-in). Use `ESTOKA_TEST_PG` to point to another server.
- **Coverage** (migrations excluded): Domain 88% · Infrastructure 85% · Application 66% · Web 24% (the Blazor screens run over SignalR and are covered by the E2E). CI publishes the Cobertura report as an artifact.
- **CI (GitHub Actions):** build with warnings as errors, tests with a containerized PostgreSQL, vulnerable-package check and E2E against the Docker image.
- **E2E (Playwright):** the Salesperson logs in → creates an order → confirms → checks the stock deduction; plus a second flow that scans one product (USB scanner) and reads another through the **camera** — Chrome gets a `.y4m` video with the EAN-13 generated by the test itself as a fake camera (`tests/e2e/ean13-video.cjs`).

```bash
cd tests/e2e && npm ci && npx playwright install chromium
```

```bash
BASE_URL=http://localhost:8080 npm run e2e --prefix tests/e2e
```

## Deploying to Render + Neon

1. **Database (Neon):** create a project at [neon.tech](https://neon.tech) with **Postgres 18** in the **AWS US East 1 (N. Virginia)** region — the same as the Render service (`virginia`), so queries do not cross the continent. Under *Connect*, **turn *Connection pooling* off** (the first-boot migrations use a session lock) and copy the connection string (`postgresql://...@...neon.tech/neondb?sslmode=require`). The URI format is accepted directly.
2. **Render:** fork/push this repository on GitHub. In [Render](https://render.com), choose **New → Blueprint** and select the repository — `render.yaml` creates the Docker service with a health check on `/health/live`.
   - Manual alternative: **New → Web Service → Docker**, Virginia region, health check path `/health/live`.
3. **Variables:** under *Environment*, set `ConnectionStrings__Default` to the Neon string. The blueprint uses the public demo key `estoka-demo-key` (limited role, no costs); for real use switch to `generateValue: true` and `Api__ShowKeyInDocs=false`. Keep `Demo__Enabled=true` for the demo.
4. **Deploy:** the first boot applies the migrations and generates the demo data (a few seconds). Open the Render URL and log in with the demo users.
5. **Keeping the demo awake (optional, free):** on the free tier the service sleeps after ~15 min without traffic and the next visit is slow. Create a job at [cron-job.org](https://cron-job.org) that calls `https://<your-service>.onrender.com/health/live` every 10 minutes. That endpoint does not query the database, so Neon keeps suspending when nobody is using it (saving the free tier's compute hours); a single service running all month fits in Render's free hours.
6. **Notes:** Render terminates HTTPS at the proxy — the app uses `UseForwardedHeaders` and does not force an internal redirect. WebSockets (Blazor SignalR) work natively. The Data Protection keys live in the database, so logins survive restarts and new deploys. On the free tier the service "sleeps" when idle; the first visit takes a few seconds — and if the daily reset time passed while it slept, the demo data is recreated at that moment.

## Known limitations

- No NF-e / tax integration; the order PDF is a document with no fiscal value.
- No stock reservation for drafts (stock is only deducted on confirmation, as in many small ERPs).
- Dashboard/report aggregations are partly done in memory — fine for a small company's volume; for large volumes, use views/materialized views.
- Demo users and data are public and reset daily (demo accounts protected; visitor-created users removed on reset).
- The Salesperson discount limit (10%) is fixed in code (`SalesPolicy`); a v2 could make it configurable per company.
- UI in pt-BR only (code, comments and technical docs are in English).

---

Fictional project made for a portfolio by [Vitor Valentim Silva](https://github.com/VitorValentimSilva).
