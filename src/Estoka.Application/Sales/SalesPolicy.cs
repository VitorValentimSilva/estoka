namespace Estoka.Application.Sales;

/// <summary>Business rules configured in code (simple and testable).</summary>
public static class SalesPolicy
{
    /// <summary>Maximum discount (items + order) over the gross amount for users without <c>GrantUnlimitedDiscount</c>.</summary>
    public const decimal MaxSellerDiscountPercent = 10m;
}
