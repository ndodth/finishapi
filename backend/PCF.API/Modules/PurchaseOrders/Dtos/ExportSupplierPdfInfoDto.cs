namespace PCF.API.Modules.PurchaseOrders.Dtos
{
    public class ExportSupplierPdfInfoDto
    {
        public string SupplierId { get; set; } = "";
        public string SupplierCode { get; set; } = "";
        public string SupplierNameTh { get; set; } = "";
        public string SupplierNameEn { get; set; } = "";
        public string FileName { get; set; } = "";
    }
}
