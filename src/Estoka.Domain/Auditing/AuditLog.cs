namespace Estoka.Domain.Auditing;

public enum AuditAction
{
    Criado = 1,
    Alterado = 2,
    Excluido = 3,
}

/// <summary>Audit record generated automatically by the EF Core interceptor.</summary>
public sealed class AuditLog
{
    public long Id { get; set; }
    public required string EntityName { get; set; }
    public required string EntityId { get; set; }
    public AuditAction Action { get; set; }
    /// <summary>JSON with the previous values (changed fields only).</summary>
    public string? OldValues { get; set; }
    /// <summary>JSON with the new values (changed fields only).</summary>
    public string? NewValues { get; set; }
    public string? UserName { get; set; }
    public DateTimeOffset Timestamp { get; set; }
}
