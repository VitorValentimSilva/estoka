namespace Estoka.Application.Sales;

public sealed record CompanyInfo(string Name, string City, string? Document = null, string? Phone = null);

/// <summary>Generates the printable order PDF (implemented with QuestPDF in Infrastructure).</summary>
public interface IOrderDocumentRenderer
{
    byte[] RenderPdf(SalesOrderDetails order, CompanyInfo company);
}
