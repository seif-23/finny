using System.ComponentModel.DataAnnotations;
using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.Web.ModelViews;

public class JarTransferViewModel
{
    public required IReadOnlyList<Jar> Jars { get; set; }

    [Required(ErrorMessage = "Please select a source jar.")]
    public JarType Source { get; set; }

    [Required(ErrorMessage = "Please select a destination jar.")]
    public JarType Destination { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Transfer amount must be at least 1.")]
    public int Amount { get; set; }
}
