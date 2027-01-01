<p align="center">
  <img src="docs/images/cover.png" alt="billingApplication: an invoice receipt in console type" width="100%">
</p>

<p align="center">
  <img src="https://img.shields.io/badge/C%23-.NET_10-purple?style=flat-square&labelColor=1b1428&logo=csharp" alt="C#">
  <img src="https://img.shields.io/badge/Dapper-Micro--ORM-blue?style=flat-square&labelColor=1b1428" alt="Dapper">
  <img src="https://img.shields.io/badge/SQL_Server-Database-CC2927?style=flat-square&labelColor=1b1428&logo=microsoftsqlserver" alt="SQL Server">
  <img src="https://img.shields.io/badge/Tests-92%20passing-brightgreen?style=flat-square&labelColor=1b1428" alt="Tests">
  <img src="https://img.shields.io/badge/Coverage-100%25-brightgreen?style=flat-square&labelColor=1b1428" alt="Coverage">
  <img src="https://img.shields.io/badge/License-MIT-green?style=flat-square&labelColor=1b1428" alt="License">
  <img src="https://img.shields.io/github/actions/workflow/status/Lantieridev/billingApplication/ci.yml?branch=billing-console&style=flat-square&labelColor=1b1428&label=CI" alt="CI">
</p>

<p align="center">
  <a href="#-features">Features</a> ·
  <a href="#-architecture">Architecture</a> ·
  <a href="#-setup">Setup</a> ·
  <a href="#-testing">Testing</a>
</p>

---

A console-based billing management system: create invoices, manage a product catalog with stock tracking, and manage customers. Built to demonstrate the Repository pattern and a clean, layered architecture in C#.

## 🚀 Features
- **Invoices**: create a full invoice (customer + payment method + line items), with per-line stock validation and server-side VAT calculation (configurable `Billing:DefaultVatRate` in `appsettings.json`, default `21%`, allowed rates: `0`, `10.5`, `21`, `27`, rounded to 2 decimals half-away-from-zero). Invoices are never hard-deleted; they have an `Estado` (`Emitida` / `Anulada`) and can be cancelled via `CancelInvoiceAsync` (which restores product stock in a single transaction). `DeleteAsync` throws `NotSupportedException` (405-equivalent). `GetAllInvoicesAsync(string? estado)` supports filtering by status.
- **Products**: catalog listing with unit price and stock.
- **Customers**: listing with contact info.

## 🏗️ Architecture

```
Domain/     — POCO entities (Customer, Product, Invoice, InvoiceDetail, PaymentMethod)
Data/
  Interfaces/  — IRepository<T> + per-entity repository contracts
  Repository/  — Dapper-based repository implementations
  DapperContext.cs — connection factory, reads the connection string from appsettings.json
Services/
  Interfaces/  — IInvoiceService
  InvoiceService.cs — invoice creation logic (total calculation, stock deduction)
Program.cs  — console menu (composition root: wires DI, drives the loop)
```

Repositories are injected via `Microsoft.Extensions.DependencyInjection` — no ORM tracking, no magic; every query is explicit Dapper SQL.

## ⚙️ Setup

1. **Database**: run `billingApplicationsql.sql` against your SQL Server instance to create the `BillingSystem` schema. Incremental migrations are in `migrations/` (`001_add_factura_estado.sql`, `002_add_vat_columns.sql`).
2. **Connection string**: `appsettings.json` defaults to a local `(localdb)\MSSQLLocalDB` instance. If you're not using LocalDB, put your local `ConnectionStrings:DefaultConnection` override in an unversioned `appsettings.Development.json` (git-ignored) instead of editing `appsettings.json` directly.
3. **Run**:
   ```powershell
   dotnet restore
   dotnet run --project billingApplication.csproj
   ```

## ✅ Testing

```powershell
dotnet test
```

92 tests: repository integration tests against a real, disposable SQL Server instance via [Testcontainers](https://testcontainers.com/) (requires Docker running locally), plus unit tests for `InvoiceService`'s business logic (total calculation, stock deduction) and the console UI's input-handling loop. **100% line/branch coverage**, enforced on every run via `coverlet.msbuild` (Domain entities and the console composition root in `Program.cs` are excluded from the gate) — a coverage regression fails the build, same as CI.

## 📜 Academic Context
University project focused on the Repository pattern and separation of concerns (Data / Domain / Services) in C#.

---
*Developed by [Martin Lantieri](https://github.com/Lantieridev) - 2026*
