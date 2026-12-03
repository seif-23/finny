using System.ComponentModel.DataAnnotations;

namespace FinnyApp.Web.Models.ModelViews;

public class AssetTradeViewModel
{
    [Range(1, int.MaxValue)]
    public int AssetId { get; set; }

    [Range(typeof(decimal), "0.01", "1000000")]
    public decimal Quantity { get; set; }
}
