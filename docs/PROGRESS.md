# Estoka progress

**English** | [Português](PROGRESSO.md)

Legend: ✅ done · 🚧 in progress · ⏳ pending

## Phase 1 — Foundation ✅
- ✅ `Estoka.sln` solution, Domain / Application / Infrastructure / Web layers, test projects
- ✅ `Directory.Build.props` (nullable, TreatWarningsAsErrors in `src/`), `Directory.Packages.props` (CPM), `.editorconfig`, `global.json`
- ✅ `dotnet-ef` as a local tool (`dotnet-tools.json`)
- ✅ Domain: Category, Supplier, Product, Customer (individual/company + CPF/CNPJ), StockMovement, SalesOrder/Item, AuditLog
- ✅ Rules: stock never negative, order state machine, price/cost snapshot, totals
- ✅ EF Core 10 + Npgsql: Fluent API configurations, snake_case, indexes (trigram for search), check constraints
- ✅ Optimistic concurrency through `xmin` (Product and SalesOrder) + retry when confirming an order
- ✅ Audit interceptor (CreatedAt/By, UpdatedAt/By, soft delete, AuditLog with before/after in jsonb)
- ✅ Versioned initial migration; applied at startup
- ✅ Deterministic seed: 8 categories, 10 suppliers, 120 products, 60 customers, ~260 orders over 90 days, consistent movements, products below the minimum
- ✅ Unit tests (domain, CPF/CNPJ, connection string, reset schedule, permissions)
- ✅ Integration tests with a real Postgres (seed, stock × movements consistency, last-item concurrency, order flow, authorization in the service, audit)

## Phase 2 — Authentication + layout + master data ✅
- ✅ ASP.NET Core Identity with a cookie (`estoka.auth`), no public sign-up; SSR login with antiforgery and deactivated-user blocking
- ✅ "Demo access" box (a click fills in e-mail/password)
- ✅ Per-permission policies derived from the same matrix the services use; `AuthorizeRouteView` + `AuthorizeView` in the menu
- ✅ Current user propagated to the Blazor Server circuit (CircuitHandler) and to HTTP requests (middleware)
- ✅ Periodic session revalidation (a deactivated user/changed role drops the circuit)
- ✅ Data Protection keys in the database (`data_protection_keys`)
- ✅ MudBlazor 9 layout: AppBar, responsive Drawer, light/dark theme saved in a cookie, breadcrumbs, avatar with menu, demo banner, configurable footer (`Branding`)
- ✅ Products: MudDataGrid with server-side paging/sorting/filtering, name/SKU search, category and "below minimum" filters, dialog with FluentValidation, movement history, margin hidden from the Salesperson
- ✅ Categories, Suppliers, Customers: CRUD with validation (CPF/CNPJ, e-mail, masked phone/ZIP), delete confirmation, snackbars
- ✅ `/health` with a database check; `PORT`, forwarded headers
- ✅ HTTP integration tests: redirect to login, login of the 3 profiles, wrong password, deactivated user, health

## Phase 3 — Stock, orders and dashboard ✅
- ✅ Stock: movement list (filters by type, period, text and product), register stock-in and inventory adjustment (by counted quantity)
- ✅ "Stock-in" shortcut on dashboard alerts opens the dialog with the product and the suggested quantity
- ✅ Orders: list with filters by status, period and customer; a click opens the order
- ✅ Order screen: customer and product autocomplete, editable items, real-time totals, insufficient-stock warning, buttons following the flow (confirm, invoice, deliver, cancel with a reason) and a timeline
- ✅ The Salesperson cannot change the list price (only grant a discount) — the rule is also in the service
- ✅ Order PDF (QuestPDF, Community license) at `/pedidos/{id}/pdf`
- ✅ Dashboard: revenue, orders, average ticket (with variation vs. the same period of the previous month), items below the minimum, 30-day chart, sales by category, top 5, alerts and recent orders
- ✅ ProblemDetails for errors in downloads/API
- ✅ Playwright E2E (`tests/e2e/pedido-vendedor.cjs`): the Salesperson creates and confirms an order and the stock is deducted
- ✅ Integration tests: dashboard consistent with the orders, authenticated PDF, 404 as ProblemDetails

## Phase 4 — Reports, audit, API, Docker, screenshots and documentation ✅
- ✅ Reports: sales by period (daily + payment method + margin), ABC curve, stock position — Excel (ClosedXML) and PDF (QuestPDF)
- ✅ Users (Admin): list, create, change role, activate/deactivate (security stamp ends sessions), with audit
- ✅ Audit (Admin/Manager): filters by entity, action, user and period; before/after diff
- ✅ REST API `/api/v1` with an API key (`X-Api-Key`), ProblemDetails, native OpenAPI (`/openapi/v1.json`) and Scalar (`/scalar`)
- ✅ Multi-stage Dockerfile (sdk → aspnet, non-root user), `.dockerignore`, `docker-compose.yml`, `render.yaml`
- ✅ Image tested: `docker build` + container against the local Postgres (PORT, connection URI, forwarded headers, WebSockets, PDF/Excel, E2E)
- ✅ Screenshots in `docs/screenshots` (1440px and 390px, light and dark) reviewed and adjusted
- ✅ README, CLAUDE.md

## Final check
- ✅ `dotnet build` without warnings · `dotnet test` 88 tests (45 unit + 43 integration) passing
- ✅ Salesperson Playwright E2E (local and in the container)

## Round 1 after v1 — fixes, security, CI and observability ✅
- ✅ Demo reset runs on startup if its time passed while the service was "sleeping" (recorded in `system_settings`)
- ✅ Reset removes users created by visitors; demo accounts protected from deactivation/role change
- ✅ 10% discount limit for the Salesperson and the API (`GrantUnlimitedDiscount` for Manager/Admin), with a warning on the order screen
- ✅ Stock-in/adjustment finds inactive products
- ✅ Readable products table on mobile (SKU below the name)
- ✅ Rate limiting (login 10/min and API 120/min per IP), CSP, HSTS, nosniff, Referrer/Permissions-Policy, COOP
- ✅ `/health` without error details outside development; Scalar key only with `Api:ShowKeyInDocs`
- ✅ OpenTelemetry (HTTP/Npgsql/use-case traces, business metrics, logs) through optional OTLP — validated with a local receiver
- ✅ GitHub Actions: build, tests with Postgres, coverage, vulnerable-package gate, E2E against the Docker image; Dependabot
- ✅ 103 tests (48 unit + 55 integration) passing

## Round 2 — barcode scanner ✅
- ✅ GTIN on the product (EAN-13/EAN-8/UPC-A/GTIN-14), GS1 check digit, unique (partial index), lookup by code in the list and in the autocomplete
- ✅ "Bipar produto" field on the order (each scan adds 1 unit) and on stock-in/adjustment (selects the product, inactive ones included)
- ✅ Camera scanning: native BarcodeDetector + ZXing 0.23 (Apache-2.0) fallback served locally; permission/HTTPS messages
- ✅ API `GET /api/v1/products/barcode/{code}` (200/404/422)
- ✅ Seed with fictional EAN-13s (GS1 prefix "20") and automatic fill-in on existing databases
- ✅ 122 tests (61 + 61) and a camera E2E with a fake video generated by the test, also in CI

## Maintenance — dependencies ✅
- ✅ Published demo: https://estoka-bbzi.onrender.com (Render Virginia + Neon Postgres 18)
- ✅ Dependabot updates consolidated: EF Core/ASP.NET Core 10.0.15, OpenTelemetry 1.21.0, Scalar 2.20.0, xunit.v3 4.0.3, actions (checkout/setup-node/upload-artifact v7, setup-dotnet v6)
- ✅ Dependabot ignores Microsoft/EF/Npgsql majors (the project stays on .NET 10 LTS)
- ✅ MudBlazor 9.13, QuestPDF 2026.9.2, Scalar 3.0, Playwright 1.65; transitive versions pinned by CPM (EF Core 10.0.15 in every project); Docker images pinned to .NET 10

## Demo publishing 🚧
- ✅ `/health/live` (no database) for Render's health check and for the ping that keeps the demo awake — Neon suspends when there is no use
- ✅ Render in the Virginia region + Neon in AWS us-east-1 (same region)
- ⏳ Create Neon + Blueprint on Render, ping on cron-job.org and fill in the demo links in the README

## Missing / next steps (v2)
- NF-e in the test environment (Focus NFe) + a simulated provider in the demo
- Multi-tenancy — billing/subscription is out of scope for the portfolio
- Installable PWA (no offline: Blazor Server needs a connection)
