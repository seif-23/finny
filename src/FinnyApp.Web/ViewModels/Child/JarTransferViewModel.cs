using System.ComponentModel.DataAnnotations;
using FinnyApp.DAL.Database.Entities;

namespace FinnyApp.Web.ViewModels.Child;

public class JarTransferViewModel
{
    public List<Jar> Jars { get; set; } = new();

    [Required]
    public JarType From { get; set; }

    [Required]
    public JarType To { get; set; }

    [Range(1, int.MaxValue)]
    public int Amount { get; set; }
}
