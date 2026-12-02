using System.ComponentModel.DataAnnotations;

namespace FinnyApp.Web.Models
{
    public class JarItemViewModel
    {
        public string Type { get; set; } = string.Empty; 
        public string DisplayName { get; set; } = string.Empty;
        public string Icon { get; set; } = string.Empty;
        public string ColorClass { get; set; } = string.Empty;
        public decimal Balance { get; set; }
        public int Percentage { get; set; }
    }

    public class JarTransferPageViewModel
    {
        public List<JarItemViewModel> Jars { get; set; } = new();

        [Required(ErrorMessage = "Please select source jar")]
        public string SourceJar { get; set; } = "Spend";

        [Required(ErrorMessage = "Please select destination jar")]
        public string DestinationJar { get; set; } = "Save";

        [Required(ErrorMessage = "Please enter transfer amount")]
        [Range(1, 1000000, ErrorMessage = "Amount must be greater than 0")]
        public decimal Amount { get; set; }

        public decimal TotalBalance => Jars.Sum(j => j.Balance);
    }
}