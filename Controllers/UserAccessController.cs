using System.Security.Claims;
using _2627_2221050255_BaiThi.Data;
using _2627_2221050255_BaiThi.Models;
using _2627_2221050255_BaiThi.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace _2627_2221050255_BaiThi.Controllers;

[Authorize(Roles = "Admin")]
public sealed class UserAccessController(
    UserManager<IdentityUser> userManager,
    ApplicationDbContext db) : Controller
{
    private static readonly string[] ApplicationRoles =
        ["Admin", "TrainingOffice", "LanguageCenter", "Faculty", "Lecturer", "Student"];

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken cancellationToken)
    {
        var users = await userManager.Users.AsNoTracking().OrderBy(x => x.Email).Take(200).ToListAsync(cancellationToken);
        var rows = new List<UserAccessRowViewModel>();
        foreach (var user in users)
        {
            var roles = await userManager.GetRolesAsync(user);
            var facultyClaim = (await userManager.GetClaimsAsync(user)).FirstOrDefault(x => x.Type == "facultyId");
            var student = await db.Students.AsNoTracking().SingleOrDefaultAsync(x => x.IdentityUserId == user.Id, cancellationToken);
            rows.Add(new UserAccessRowViewModel
            {
                User = user,
                Role = roles.FirstOrDefault(ApplicationRoles.Contains) ?? "",
                FacultyId = int.TryParse(facultyClaim?.Value, out var facultyId) ? facultyId : null,
                StudentId = student?.Id
            });
        }
        return View(new UserAccessViewModel
        {
            Users = rows,
            Faculties = await db.Faculties.AsNoTracking().OrderBy(x => x.Name).ToListAsync(cancellationToken),
            Students = await db.Students.AsNoTracking().OrderBy(x => x.StudentNumber).ToListAsync(cancellationToken),
            Message = TempData["Message"] as string
        });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AssignRole(AssignRoleViewModel model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid || !ApplicationRoles.Contains(model.Role, StringComparer.Ordinal))
        {
            TempData["Message"] = "Dữ liệu vai trò không hợp lệ.";
            return RedirectToAction(nameof(Index));
        }
        var user = await userManager.FindByIdAsync(model.UserId);
        if (user is null) return NotFound();
        if (model.Role is "Faculty" or "Lecturer"
            && (!model.FacultyId.HasValue || !await db.Faculties.AnyAsync(x => x.Id == model.FacultyId, cancellationToken)))
        {
            TempData["Message"] = "Vai trò khoa/giảng viên cần khoa hợp lệ.";
            return RedirectToAction(nameof(Index));
        }
        if (model.Role == "Student"
            && (!model.StudentId.HasValue || !await db.Students.AnyAsync(x => x.Id == model.StudentId, cancellationToken)))
        {
            TempData["Message"] = "Vai trò sinh viên cần hồ sơ sinh viên hợp lệ.";
            return RedirectToAction(nameof(Index));
        }
        if (model.Role == "Student")
        {
            var linkedStudent = await db.Students.AsNoTracking().SingleOrDefaultAsync(x => x.Id == model.StudentId, cancellationToken);
            if (linkedStudent?.IdentityUserId is not null && linkedStudent.IdentityUserId != user.Id)
            {
                TempData["Message"] = "Hồ sơ sinh viên đã được liên kết với tài khoản khác.";
                return RedirectToAction(nameof(Index));
            }
        }

        var existingRoles = await userManager.GetRolesAsync(user);
        if (existingRoles.Contains("Admin", StringComparer.Ordinal) && model.Role != "Admin"
            && await userManager.GetUsersInRoleAsync("Admin") is { Count: <= 1 })
        {
            TempData["Message"] = "Không thể hạ quyền quản trị viên cuối cùng.";
            return RedirectToAction(nameof(Index));
        }
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var removed = await userManager.RemoveFromRolesAsync(user, existingRoles.Where(ApplicationRoles.Contains));
        if (!removed.Succeeded)
        {
            TempData["Message"] = string.Join("; ", removed.Errors.Select(x => x.Description));
            return RedirectToAction(nameof(Index));
        }
        var assigned = await userManager.AddToRoleAsync(user, model.Role);
        if (!assigned.Succeeded)
        {
            TempData["Message"] = string.Join("; ", assigned.Errors.Select(x => x.Description));
            return RedirectToAction(nameof(Index));
        }

        var claims = await userManager.GetClaimsAsync(user);
        foreach (var claim in claims.Where(x => x.Type == "facultyId"))
            await userManager.RemoveClaimAsync(user, claim);
        if (model.Role is "Faculty" or "Lecturer")
        {
            var claimResult = await userManager.AddClaimAsync(user, new Claim("facultyId", model.FacultyId!.Value.ToString()));
            if (!claimResult.Succeeded)
            {
                TempData["Message"] = string.Join("; ", claimResult.Errors.Select(x => x.Description));
                return RedirectToAction(nameof(Index));
            }
        }
        if (model.Role == "Student")
        {
            var student = await db.Students.SingleAsync(x => x.Id == model.StudentId, cancellationToken);
            var oldStudent = await db.Students.SingleOrDefaultAsync(x => x.IdentityUserId == user.Id, cancellationToken);
            if (oldStudent is not null) oldStudent.IdentityUserId = null;
            student.IdentityUserId = user.Id;
            await db.SaveChangesAsync(cancellationToken);
        }
        else
        {
            var linkedStudent = await db.Students.SingleOrDefaultAsync(x => x.IdentityUserId == user.Id, cancellationToken);
            if (linkedStudent is not null) linkedStudent.IdentityUserId = null;
            await db.SaveChangesAsync(cancellationToken);
        }
        await transaction.CommitAsync(cancellationToken);
        TempData["Message"] = "Đã cập nhật vai trò và phạm vi dữ liệu.";
        return RedirectToAction(nameof(Index));
    }
}
