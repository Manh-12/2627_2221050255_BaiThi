using System.Security.Claims;
using _2627_2221050255_BaiThi.Data;
using _2627_2221050255_BaiThi.Models;
using _2627_2221050255_BaiThi.ViewModels;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;

namespace _2627_2221050255_BaiThi.Services;

public sealed record CatalogMutationResult(int StatusCode, string Message, int? Id = null);

public interface IAcademicCatalogService
{
    Task<CatalogMutationResult> SaveFacultyAsync(FacultyCatalogEditVm model, string? userId, CancellationToken cancellationToken);
    Task<CatalogMutationResult> DeleteFacultyAsync(int id, string? userId, CancellationToken cancellationToken);
    Task<CatalogMutationResult> SaveMajorAsync(MajorEditVm model, string? userId, CancellationToken cancellationToken);
    Task<CatalogMutationResult> DeleteMajorAsync(int id, string? userId, CancellationToken cancellationToken);
    Task<CatalogMutationResult> SaveAdmissionYearAsync(AdmissionYearEditVm model, string? userId, CancellationToken cancellationToken);
    Task<CatalogMutationResult> DeleteAdmissionYearAsync(int id, string? userId, CancellationToken cancellationToken);
    Task<CatalogMutationResult> SaveClassAsync(CatalogClassEditVm model, string? userId, CancellationToken cancellationToken);
    Task<CatalogMutationResult> DeleteClassAsync(int id, string? userId, CancellationToken cancellationToken);
}

public sealed class AcademicCatalogService(
    ApplicationDbContext db,
    ILogger<AcademicCatalogService> logger) : IAcademicCatalogService
{
    public async Task<CatalogMutationResult> SaveFacultyAsync(FacultyCatalogEditVm model, string? userId, CancellationToken cancellationToken)
    {
        var entity = model.Id.HasValue
            ? await db.Faculties.FindAsync([model.Id.Value], cancellationToken)
            : new Faculty();
        if (entity is null) return Missing("Không tìm thấy khoa.");
        if (!model.Id.HasValue) db.Faculties.Add(entity);
        entity.Code = model.FacultyCode.Trim().ToUpperInvariant();
        entity.Name = model.FacultyName.Trim();
        entity.Description = model.Description?.Trim();
        entity.IsActive = model.IsActive;
        return await PersistAsync(entity, userId, model.Id.HasValue ? "Cập nhật khoa thành công." : "Thêm khoa thành công.", cancellationToken);
    }

    public async Task<CatalogMutationResult> DeleteFacultyAsync(int id, string? userId, CancellationToken cancellationToken)
    {
        var entity = await db.Faculties.FindAsync([id], cancellationToken);
        if (entity is null) return Missing("Không tìm thấy khoa.");
        if (await db.Majors.AnyAsync(x => x.FacultyId == id, cancellationToken)
            || await db.Classes.AnyAsync(x => x.FacultyId == id, cancellationToken)
            || await db.Students.AnyAsync(x => x.FacultyId == id, cancellationToken))
            return Conflict("Khoa đang được ngành, lớp hoặc sinh viên tham chiếu nên không thể xóa.");
        db.Faculties.Remove(entity);
        return await PersistAsync(entity, userId, "Đã xóa khoa.", cancellationToken);
    }

    public async Task<CatalogMutationResult> SaveMajorAsync(MajorEditVm model, string? userId, CancellationToken cancellationToken)
    {
        if (!await db.Faculties.AnyAsync(x => x.Id == model.FacultyId, cancellationToken))
            return BadRequest("Khoa được chọn không tồn tại.");
        var entity = model.Id.HasValue
            ? await db.Majors.FindAsync([model.Id.Value], cancellationToken)
            : new Major();
        if (entity is null) return Missing("Không tìm thấy ngành.");
        if (!model.Id.HasValue) db.Majors.Add(entity);
        entity.MajorCode = model.MajorCode.Trim().ToUpperInvariant();
        entity.MajorName = model.MajorName.Trim();
        entity.FacultyId = model.FacultyId;
        entity.Description = model.Description?.Trim();
        entity.IsActive = model.IsActive;
        return await PersistAsync(entity, userId, model.Id.HasValue ? "Cập nhật ngành thành công." : "Thêm ngành thành công.", cancellationToken);
    }

    public async Task<CatalogMutationResult> DeleteMajorAsync(int id, string? userId, CancellationToken cancellationToken)
    {
        var entity = await db.Majors.FindAsync([id], cancellationToken);
        if (entity is null) return Missing("Không tìm thấy ngành.");
        if (await db.Classes.AnyAsync(x => x.MajorId == id, cancellationToken))
            return Conflict("Ngành đang có lớp liên kết nên không thể xóa.");
        db.Majors.Remove(entity);
        return await PersistAsync(entity, userId, "Đã xóa ngành.", cancellationToken);
    }

    public async Task<CatalogMutationResult> SaveAdmissionYearAsync(AdmissionYearEditVm model, string? userId, CancellationToken cancellationToken)
    {
        var entity = model.Id.HasValue
            ? await db.AdmissionYears.FindAsync([model.Id.Value], cancellationToken)
            : new AdmissionYear();
        if (entity is null) return Missing("Không tìm thấy khóa tuyển sinh.");
        if (!model.Id.HasValue)
        {
            entity.IsSample = false;
            db.AdmissionYears.Add(entity);
        }
        entity.YearCode = model.YearCode.Trim().ToUpperInvariant();
        entity.YearName = model.YearName.Trim();
        entity.EnrollmentYear = model.EnrollmentYear;
        entity.IsActive = model.IsActive;
        return await PersistAsync(entity, userId, model.Id.HasValue ? "Cập nhật khóa thành công." : "Thêm khóa thành công.", cancellationToken);
    }

    public async Task<CatalogMutationResult> DeleteAdmissionYearAsync(int id, string? userId, CancellationToken cancellationToken)
    {
        var entity = await db.AdmissionYears.FindAsync([id], cancellationToken);
        if (entity is null) return Missing("Không tìm thấy khóa tuyển sinh.");
        if (await db.Classes.AnyAsync(x => x.AdmissionYearId == id, cancellationToken))
            return Conflict("Khóa tuyển sinh đã có lớp liên kết nên không thể xóa.");
        db.AdmissionYears.Remove(entity);
        return await PersistAsync(entity, userId, "Đã xóa khóa tuyển sinh.", cancellationToken);
    }

    public async Task<CatalogMutationResult> SaveClassAsync(CatalogClassEditVm model, string? userId, CancellationToken cancellationToken)
    {
        var major = await db.Majors.SingleOrDefaultAsync(x => x.Id == model.MajorId, cancellationToken);
        if (major is null) return BadRequest("Ngành được chọn không tồn tại.");
        var year = await db.AdmissionYears.SingleOrDefaultAsync(x => x.Id == model.AdmissionYearId, cancellationToken);
        if (year is null) return BadRequest("Khóa tuyển sinh được chọn không tồn tại.");
        var entity = model.Id.HasValue
            ? await db.Classes.FindAsync([model.Id.Value], cancellationToken)
            : new StudentClass();
        if (entity is null) return Missing("Không tìm thấy lớp.");
        if ((!major.IsActive && entity.MajorId != major.Id)
            || (!year.IsActive && entity.AdmissionYearId != year.Id))
            return BadRequest("Chỉ được gán lớp sang ngành và khóa đang hoạt động.");
        if (!model.Id.HasValue) db.Classes.Add(entity);
        entity.Code = model.ClassCode.Trim().ToUpperInvariant();
        entity.Name = model.ClassName.Trim();
        entity.MajorId = major.Id;
        entity.FacultyId = major.FacultyId;
        entity.AdmissionYearId = year.Id;
        entity.Description = model.Description?.Trim();
        entity.IsActive = model.IsActive;
        return await PersistAsync(entity, userId, model.Id.HasValue ? "Cập nhật lớp thành công." : "Thêm lớp thành công.", cancellationToken);
    }

    public async Task<CatalogMutationResult> DeleteClassAsync(int id, string? userId, CancellationToken cancellationToken)
    {
        var entity = await db.Classes.FindAsync([id], cancellationToken);
        if (entity is null) return Missing("Không tìm thấy lớp.");
        if (await db.Students.AnyAsync(x => x.ClassId == id, cancellationToken))
            return Conflict("Lớp đã có sinh viên liên kết nên không thể xóa.");
        db.Classes.Remove(entity);
        return await PersistAsync(entity, userId, "Đã xóa lớp.", cancellationToken);
    }

    private async Task<CatalogMutationResult> PersistAsync(object entity, string? userId, string message, CancellationToken cancellationToken)
    {
        var state = db.Entry(entity).State;
        db.AuditLogs.Add(new AuditLog
        {
            Action = state == EntityState.Added ? "Create" : state == EntityState.Deleted ? "Delete" : "Update",
            EntityName = entity.GetType().Name,
            UserId = userId,
            Details = message,
            RelatedEntity = entity
        });
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return new CatalogMutationResult(StatusCodes.Status200OK, message, GetId(entity));
        }
        catch (DbUpdateException exception)
        {
            logger.LogWarning(exception, "Academic catalogue persistence failed for {EntityType}", entity.GetType().Name);
            return Conflict("Mã đã tồn tại hoặc dữ liệu đang được tham chiếu; thay đổi chưa được lưu.");
        }
    }

    private static int? GetId(object entity) =>
        entity.GetType().GetProperty("Id")?.GetValue(entity) is int id ? id : null;

    private static CatalogMutationResult Missing(string message) => new(StatusCodes.Status404NotFound, message);
    private static CatalogMutationResult BadRequest(string message) => new(StatusCodes.Status400BadRequest, message);
    private static CatalogMutationResult Conflict(string message) => new(StatusCodes.Status409Conflict, message);
}
