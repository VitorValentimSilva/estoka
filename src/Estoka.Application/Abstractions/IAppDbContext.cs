using Estoka.Domain.Auditing;
using Estoka.Domain.Catalog;
using Estoka.Domain.Customers;
using Estoka.Domain.Inventory;
using Estoka.Domain.Sales;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace Estoka.Application.Abstractions;

/// <summary>
/// Data access port used by the use cases. Exposes the EF Core DbSets directly
/// (no generic repository): the DbContext already is a Unit of Work + Repository.
/// </summary>
public interface IAppDbContext : IAsyncDisposable, IDisposable
{
    DbSet<Category> Categories { get; }
    DbSet<Supplier> Suppliers { get; }
    DbSet<Product> Products { get; }
    DbSet<Customer> Customers { get; }
    DbSet<StockMovement> StockMovements { get; }
    DbSet<SalesOrder> SalesOrders { get; }
    DbSet<SalesOrderItem> SalesOrderItems { get; }
    DbSet<AuditLog> AuditLogs { get; }

    DatabaseFacade Database { get; }
    ChangeTracker ChangeTracker { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}

/// <summary>
/// Creates one context per operation. In Blazor Server the DI scope lasts the whole circuit,
/// so one DbContext per operation avoids a shared context and stale data.
/// </summary>
public interface IAppDbContextFactory
{
    Task<IAppDbContext> CreateAsync(CancellationToken cancellationToken = default);
}
