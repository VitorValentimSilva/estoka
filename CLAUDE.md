# CLAUDE.md — guide for future sessions

Estoka: inventory and sales dashboard (portfolio), .NET 10 + Blazor Interactive Server + MudBlazor 9 + EF Core 10/PostgreSQL.
Demo for the fictional company "Distribuidora Bom Preço" (Campinas – SP). UI and user-facing messages are in **pt-BR**;
code, comments and technical docs are in **English**.

## Commands

```bash
pg_ctlcluster 16 main start            # local Postgres (user/password/database: estoka/estoka/estoka)
dotnet tool restore                    # local dotnet-ef (dotnet-tools.json)
dotnet build                           # must end with 0 warnings (TreatWarningsAsErrors in src/)
dotnet test                            # unit + integration (Microsoft.Testing.Platform through global.json)
dotnet test --project tests/Estoka.IntegrationTests --filter-method "*Concorr*"
dotnet run --project src/Estoka.Web    # http://localhost:5016 (Development)
dotnet ef migrations add Name -p src/Estoka.Infrastructure -s src/Estoka.Web -o Persistence/Migrations
cd tests/e2e && npm ci                                                   # Playwright for the E2E (CI installs chromium)
BASE_URL=http://localhost:8080 node tests/e2e/pedido-vendedor.cjs      # order E2E
BASE_URL=http://localhost:8080 node tests/e2e/codigo-de-barras.cjs     # scanner E2E (fake camera with a .y4m video)
dotnet test --coverage --coverage-output-format cobertura --coverage-output coverage.cobertura.xml
BASE_URL=... ORDER_ID=<guid> node tests/e2e/screenshots.cjs            # regenerates docs/screenshots
```

## Architecture (lean Clean Architecture)

- `Estoka.Domain` — entities with behavior; no dependencies. Rules: `Product.RegisterMovement` (the only place that changes stock; never negative; movement quantity is **signed**), `SalesOrder` (state machine Rascunho → Confirmado → Faturado → Entregue | Cancelado; totals).
- `Estoka.Application` — use-case services (one per aggregate), DTOs (records), inputs (mutable classes for MudForm) + FluentValidation validators, `RolePermissions` (role → permission matrix), ports (`IAppDbContext`, `IAppDbContextFactory`, `ICurrentUser`, `IReportExporter`, `IOrderDocumentRenderer`, `IUserAdminService`).
- `Estoka.Infrastructure` — `AppDbContext` (Identity + DataProtection), `IEntityTypeConfiguration`s, migrations, `AuditSaveChangesInterceptor`, demo seed/reset, Identity (sign-in manager that blocks inactive users), QuestPDF/ClosedXML exporters, `ConnectionStringHelper` (accepts URIs).
- `Estoka.Web` — Blazor (Components/Pages/*), minimal API (`Api/`), download endpoints (`Endpoints/`), authentication/policies (`Infrastructure/`).

## Conventions and rules

- **No generic repository.** Services use `IAppDbContextFactory` → **one DbContext per operation** (`await using var db = await dbFactory.CreateAsync(ct)`), never a long-lived context in the circuit.
- **Authorization in the service** always: the first line is `user.Demand(Permission.X)`. Cost/margin only with `Permission.ViewCost` (DTOs carry `null` for those who cannot). The UI hides it, but the service enforces it.
- Business exceptions: `DomainException` (friendly pt-BR message), `NotFoundException`, `ForbiddenException`, `ConcurrencyConflictException`, `ValidationException` (FluentValidation). The UI uses `Snackbar.RunAsync(...)`; the API turns them into ProblemDetails (`Endpoints/ExceptionMapping.cs`).
- Every stock change creates a `StockMovement`; operations touching several aggregates run in a transaction (`db.Database.BeginTransactionAsync`). Order confirmation/cancellation use a concurrency retry (`xmin`).
- Soft delete (`ISoftDeletable`) with a query filter on master data. For history (orders/movements of deleted records) use `IgnoreQueryFilters()`.
- Dates: `DateTimeOffset` UTC in the database; convert with `BrazilTime` (America/Sao_Paulo). Money `decimal(18,2)`, quantities `(18,3)`; format with `UiExtensions.Money()/Qty()`.
- snake_case database (EFCore.NamingConventions). Trigram indexes (`gin_trgm_ops`) for `ILIKE` searches.
- Packages: versions only in `Directory.Packages.props` (CPM).
- Simple commercial rules live in `SalesPolicy` (e.g. max. 10% discount without `GrantUnlimitedDiscount`).
- Telemetry: use `EstokaTelemetry.Source`/counters (System.Diagnostics) in the Application layer; OpenTelemetry is configured only in the Web project (`TelemetrySetup`).
- Web security: `SecuritySetup` (per-IP rate limiting on `/login` POST and `/api`, CSP and other headers). When adding a CDN/external scripts, update the CSP.
- Demo: `DemoUsers` accounts are protected in `UserAdminService`; the reset (`DemoResetBackgroundService`) runs on schedule or at startup if overdue (`system_settings`).
- Barcodes: `Gtin` (Domain) validates/normalizes; `Product.SetBarcode`; lookup through `ProductService.FindByBarcodeAsync`. The UI reuses `BarcodeField` (USB/typing + camera) and `BarcodeScannerDialog` (`wwwroot/js/barcode.js`: native BarcodeDetector, ZXing fallback in `wwwroot/lib/zxing`). Demo codes: `DemoDataSeeder.DemoBarcode` (prefix "20").
- Comments follow Better Comments tags: `// *` explanation, `// !` warning/hard constraint, `// ?` the why / workaround, `// TODO`. XML docs (`/// <summary>`) stay plain.
- Small commits with English Conventional Commit messages (`feat: …`, `fix: …`, `docs: …`). Update `docs/PROGRESS.md` (and `docs/PROGRESSO.md`).
- READMEs and progress files are bilingual: `README.md` (EN) / `README.pt-BR.md`, `docs/PROGRESS.md` / `docs/PROGRESSO.md`. Keep each pair in sync.

## Known gotchas

- Razor: `switch { < 12 => ... }` inside `.razor` is read as a tag — use if/ternary.
- MudBlazor 9: generic `MudChart<T>` with `ChartSeries<T>`/`ChartData<T>`; `MudTabs` has no `PanelClass` (use `TabPanelsClass`); `MudText` uses `HtmlTag`.
- `FluentValidation.Severity` × `MudBlazor.Severity`: in files with both, use `@using FV = FluentValidation`.
- .NET 10: in `IExceptionHandler`, `Request.Path` is already the handler's (`/erro`); use `IExceptionHandlerPathFeature.Path`.
- Docker: `publish` must restore with the `.razor` files present (otherwise `blazor.web.js` is not included).
- Do not run `pkill -f Estoka.Web` (it matches the shell itself); kill by PID.
- `IdentitySeeder.EnsureDemoUsersAsync` only resets the password when needed — rotating the security stamp drops sessions.
- Integration tests log in a lot: `EstokaFactory` raises the rate limits; the 429 is tested in `LowRateLimitFactory` (own database).
- E2E with the MudBlazor autocomplete: wait for the popover to close (`.mud-popover-open` detached) before typing in the next field.
- Running in `Production` from `bin/Debug` does not serve fingerprinted static assets — use `Development` or the published image.

## Tests

- Integration: `EstokaFactory` creates an `estoka_test_<guid>` database on Postgres (`ESTOKA_TEST_PG` for another server), runs migrations + seed and drops it at the end. `factory.ScopeAs(Roles.X)` gives an authenticated DI scope; `client.LoginAsync(email)` does a real login through the form.
- Create your own data in tests (`CreateProductAsync`, `CreateCustomerAsync`) instead of relying on specific seed items.
