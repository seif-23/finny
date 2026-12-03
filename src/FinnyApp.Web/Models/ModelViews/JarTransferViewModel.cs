using System.ComponentModel.DataAnnotations;
using FinnyApp.DAL.Entities;

namespace FinnyApp.Web.Models.ModelViews;

public class JarTransferViewModel
{
    public required IReadOnlyList<Jar> Jars { get; set; }

    [Required]
    public JarType Source { get; set; }

    [Required]
    public JarType Destination { get; set; }

    [Range(1, int.MaxValue)]
    public int Amount { get; set; }
}
