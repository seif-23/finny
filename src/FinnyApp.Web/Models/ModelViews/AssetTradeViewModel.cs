using System.ComponentModel.DataAnnotations;

namespace FinnyApp.Web.Models.ModelViews;

public class AssetTradeViewModel
{
    [Range(1, int.MaxValue, ErrorMessage = "Please select an asset.")]
    public int AssetId { get; set; }

    [Range(typeof(decimal), "0.01", "1000000", ErrorMessage = "Quantity must be between 0.01 and 1000000.")]
    public decimal Quantity { get; set; }
}
