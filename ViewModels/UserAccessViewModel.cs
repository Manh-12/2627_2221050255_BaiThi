using System.ComponentModel.DataAnnotations;
using _2627_2221050255_BaiThi.Models;
using Microsoft.AspNetCore.Identity;

namespace _2627_2221050255_BaiThi.ViewModels;

public sealed class UserAccessViewModel
{
    public List<UserAccessRowViewModel> Users { get; set; } = [];
    public List<Faculty> Faculties { get; set; } = [];
    public List<Student> Students { get; set; } = [];
    public string? Message { get; set; }
}

public sealed class UserAccessRowViewModel
{
    public IdentityUser User { get; set; } = null!;
    public string Role { get; set; } = "";
    public int? FacultyId { get; set; }
    public int? StudentId { get; set; }
}

public sealed class AssignRoleViewModel
{
    [Required] public string UserId { get; set; } = "";
    [Required] public string Role { get; set; } = "";
    public int? FacultyId { get; set; }
    public int? StudentId { get; set; }
}
