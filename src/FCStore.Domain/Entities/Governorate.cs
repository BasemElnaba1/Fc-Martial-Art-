using FCStore.Domain.Common;

namespace FCStore.Domain.Entities;

public class Governorate : BaseEntity
{
    public string NameEn { get; set; } = string.Empty;
    public string NameAr { get; set; } = string.Empty;
    public string? BostaCityCode { get; set; }
    public decimal ShippingFee { get; set; }
    public string EstimatedDeliveryTime { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;
    public int DisplayOrder { get; set; }
}
