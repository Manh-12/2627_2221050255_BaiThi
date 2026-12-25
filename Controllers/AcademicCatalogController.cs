using ClosedXML.Excel;
using _2627_2221050255_BaiThi.Data;
using _2627_2221050255_BaiThi.Models;
using _2627_2221050255_BaiThi.Services;
using _2627_2221050255_BaiThi.ViewModels;
using DocumentFormat.OpenXml.Packaging;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace _2627_2221050255_BaiThi.Controllers;

[Authorize(Policy = "ManageAcademicStructure")]
public sealed class AcademicCatalogController(
    ApplicationDbContext db,
    IAcademicCatalogService catalogService,
    ILogger<AcademicCatalogController> logger) : Controller
{
    private const int PageSize = 20;
    private const long MaximumWorkbookLength = 20 * 1024 * 1024;
    private static readonly string[] ImportTypes = ["faculties", "majors", "admission-years", "classes"];

    [HttpGet]
    public IActionResult Index() => View();

    [HttpGet]
    public async Task<IActionResult> Lookup(CancellationToken cancellationToken)
    {
        var faculties = await db.Faculties.AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new { x.Id, x.Code, x.Name, x.IsActive }).ToListAsync(cancellationToken);
        var majors = await db.Majors.AsNoTracking().OrderBy(x => x.MajorName)
            .Select(x => new { x.Id, x.MajorCode, x.MajorName, x.FacultyId, FacultyName = x.Faculty.Name, x.IsActive }).ToListAsync(cancellationToken);
        var admissionYears = await db.AdmissionYears.AsNoTracking().OrderBy(x => x.YearCode)
            .Select(x => new { x.Id, x.YearCode, x.YearName, x.EnrollmentYear, x.IsActive, x.IsSample }).ToListAsync(cancellationToken);
        return Json(new { faculties, majors, admissionYears });
    }

    [HttpGet]
    public async Task<IActionResult> Faculties(string? search, string sort = "name", int page = 1, CancellationToken cancellationToken = default)
    {
        var query = db.Faculties.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Code.Contains(term) || x.Name.Contains(term));
        }
        var total = await query.CountAsync(cancellationToken);
        var ordered = sort.Equals("code", StringComparison.OrdinalIgnoreCase)
            ? query.OrderBy(x => x.Code)
            : query.OrderBy(x => x.Name);
        var rows = await ordered.ThenBy(x => x.Id)
            .Skip((Math.Max(1, page) - 1) * PageSize).Take(PageSize)
            .Select(x => new
            {
                x.Id,
                FacultyCode = x.Code,
                FacultyName = x.Name,
                x.Description,
                x.IsActive,
                MajorCount = x.Majors.Count,
                ClassCount = x.Classes.Count,
                StudentCount = x.Students.Count
            }).ToListAsync(cancellationToken);
        return Json(new { total, rows });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveFaculty(FacultyCatalogEditVm model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationErrors();
        var result = await catalogService.SaveFacultyAsync(model, User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, cancellationToken);
        return MutationResponse(result);
    }

    [HttpGet]
    public async Task<IActionResult> Faculty(int id, CancellationToken cancellationToken)
    {
        var item = await db.Faculties.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new FacultyCatalogEditVm
            {
                Id = x.Id, FacultyCode = x.Code, FacultyName = x.Name, Description = x.Description, IsActive = x.IsActive
            }).FirstOrDefaultAsync(cancellationToken);
        return item is null ? NotFound() : Json(item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteFaculty(int id, CancellationToken cancellationToken)
    {
        var result = await catalogService.DeleteFacultyAsync(id, User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, cancellationToken);
        return MutationResponse(result);
    }

    [HttpGet]
    public async Task<IActionResult> Majors(string? search, int? facultyId, string sort = "name", int page = 1, CancellationToken cancellationToken = default)
    {
        var query = db.Majors.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.MajorCode.Contains(term) || x.MajorName.Contains(term));
        }
        if (facultyId.HasValue) query = query.Where(x => x.FacultyId == facultyId.Value);
        var total = await query.CountAsync(cancellationToken);
        var ordered = sort.Equals("code", StringComparison.OrdinalIgnoreCase)
            ? query.OrderBy(x => x.MajorCode)
            : query.OrderBy(x => x.MajorName);
        var rows = await ordered.ThenBy(x => x.Id)
            .Skip((Math.Max(1, page) - 1) * PageSize).Take(PageSize)
            .Select(x => new
            {
                x.Id, x.MajorCode, x.MajorName, x.FacultyId, FacultyName = x.Faculty.Name,
                x.Description, x.IsActive, ClassCount = x.Classes.Count
            }).ToListAsync(cancellationToken);
        return Json(new { total, rows });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveMajor(MajorEditVm model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationErrors();
        var result = await catalogService.SaveMajorAsync(model, User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, cancellationToken);
        return MutationResponse(result);
    }

    [HttpGet]
    public async Task<IActionResult> Major(int id, CancellationToken cancellationToken)
    {
        var item = await db.Majors.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new MajorEditVm
            {
                Id = x.Id, MajorCode = x.MajorCode, MajorName = x.MajorName, FacultyId = x.FacultyId,
                Description = x.Description, IsActive = x.IsActive
            }).FirstOrDefaultAsync(cancellationToken);
        return item is null ? NotFound() : Json(item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMajor(int id, CancellationToken cancellationToken)
    {
        var result = await catalogService.DeleteMajorAsync(id, User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, cancellationToken);
        return MutationResponse(result);
    }

    [HttpGet]
    public async Task<IActionResult> AdmissionYears(string? search, string sort = "code", int page = 1, CancellationToken cancellationToken = default)
    {
        var query = db.AdmissionYears.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.YearCode.Contains(term) || x.YearName.Contains(term));
        }
        var total = await query.CountAsync(cancellationToken);
        var ordered = sort.Equals("name", StringComparison.OrdinalIgnoreCase)
            ? query.OrderBy(x => x.YearName)
            : query.OrderBy(x => x.YearCode);
        var rows = await ordered.ThenBy(x => x.Id)
            .Skip((Math.Max(1, page) - 1) * PageSize).Take(PageSize)
            .Select(x => new { x.Id, x.YearCode, x.YearName, x.EnrollmentYear, x.IsActive, x.IsSample, ClassCount = x.Classes.Count })
            .ToListAsync(cancellationToken);
        return Json(new { total, rows });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveAdmissionYear(AdmissionYearEditVm model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationErrors();
        var result = await catalogService.SaveAdmissionYearAsync(model, User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, cancellationToken);
        return MutationResponse(result);
    }

    [HttpGet]
    public async Task<IActionResult> AdmissionYear(int id, CancellationToken cancellationToken)
    {
        var item = await db.AdmissionYears.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new AdmissionYearEditVm
            {
                Id = x.Id, YearCode = x.YearCode, YearName = x.YearName, EnrollmentYear = x.EnrollmentYear, IsActive = x.IsActive
            }).FirstOrDefaultAsync(cancellationToken);
        return item is null ? NotFound() : Json(item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteAdmissionYear(int id, CancellationToken cancellationToken)
    {
        var result = await catalogService.DeleteAdmissionYearAsync(id, User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, cancellationToken);
        return MutationResponse(result);
    }

    [HttpGet]
    public async Task<IActionResult> Classes(string? search, int? facultyId, int? majorId, int? admissionYearId, string sort = "code", int page = 1, CancellationToken cancellationToken = default)
    {
        var query = db.Classes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Code.Contains(term) || x.Name.Contains(term));
        }
        if (facultyId.HasValue) query = query.Where(x => x.FacultyId == facultyId.Value);
        if (majorId.HasValue) query = query.Where(x => x.MajorId == majorId.Value);
        if (admissionYearId.HasValue) query = query.Where(x => x.AdmissionYearId == admissionYearId.Value);
        var total = await query.CountAsync(cancellationToken);
        var ordered = sort.Equals("name", StringComparison.OrdinalIgnoreCase)
            ? query.OrderBy(x => x.Name)
            : query.OrderBy(x => x.Code);
        var rows = await ordered.ThenBy(x => x.Id)
            .Skip((Math.Max(1, page) - 1) * PageSize).Take(PageSize)
            .Select(x => new
            {
                Id = x.Id, ClassCode = x.Code, ClassName = x.Name, x.MajorId, x.AdmissionYearId,
                FacultyId = x.Major == null ? x.FacultyId : x.Major.FacultyId,
                FacultyName = x.Major == null ? x.Faculty.Name : x.Major.Faculty.Name,
                MajorCode = x.Major == null ? null : x.Major.MajorCode,
                MajorName = x.Major == null ? "Chưa gán ngành" : x.Major.MajorName,
                YearCode = x.AdmissionYear == null ? null : x.AdmissionYear.YearCode,
                YearName = x.AdmissionYear == null ? "Chưa gán khóa" : x.AdmissionYear.YearName,
                x.Description, x.IsActive, StudentCount = x.Students.Count
            }).ToListAsync(cancellationToken);
        return Json(new { total, rows });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveClass(CatalogClassEditVm model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationErrors();
        var result = await catalogService.SaveClassAsync(model, User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, cancellationToken);
        return MutationResponse(result);
    }

    [HttpGet]
    public async Task<IActionResult> Class(int id, CancellationToken cancellationToken)
    {
        var item = await db.Classes.AsNoTracking().Where(x => x.Id == id)
            .Select(x => new CatalogClassEditVm
            {
                Id = x.Id, ClassCode = x.Code, ClassName = x.Name, MajorId = x.MajorId ?? 0,
                AdmissionYearId = x.AdmissionYearId ?? 0, Description = x.Description, IsActive = x.IsActive
            }).FirstOrDefaultAsync(cancellationToken);
        return item is null ? NotFound() : Json(item);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteClass(int id, CancellationToken cancellationToken)
    {
        var result = await catalogService.DeleteClassAsync(id, User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value, cancellationToken);
        return MutationResponse(result);
    }

    [HttpGet]
    public async Task<IActionResult> Export(string type, CancellationToken cancellationToken)
    {
        if (!ImportTypes.Contains(type, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { message = "Loại danh mục không hợp lệ." });
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Danh muc");
        switch (type.ToLowerInvariant())
        {
            case "faculties":
                sheet.Cell(1, 1).InsertTable(await db.Faculties.AsNoTracking().OrderBy(x => x.Code)
                    .Select(x => new { Code = x.Code, Name = x.Name, x.Description, x.IsActive }).ToListAsync(cancellationToken));
                break;
            case "majors":
                sheet.Cell(1, 1).InsertTable(await db.Majors.AsNoTracking().OrderBy(x => x.MajorCode)
                    .Select(x => new { Code = x.MajorCode, Name = x.MajorName, FacultyCode = x.Faculty.Code, x.Description, x.IsActive }).ToListAsync(cancellationToken));
                break;
            case "admission-years":
                sheet.Cell(1, 1).InsertTable(await db.AdmissionYears.AsNoTracking().OrderBy(x => x.YearCode)
                    .Select(x => new { Code = x.YearCode, Name = x.YearName, x.EnrollmentYear, x.IsActive, x.IsSample }).ToListAsync(cancellationToken));
                break;
            case "classes":
                sheet.Cell(1, 1).InsertTable(await db.Classes.AsNoTracking().OrderBy(x => x.Code)
                    .Select(x => new
                    {
                        Code = x.Code, Name = x.Name, MajorCode = x.Major == null ? "" : x.Major.MajorCode,
                        YearCode = x.AdmissionYear == null ? "" : x.AdmissionYear.YearCode,
                        x.Description, x.IsActive
                    }).ToListAsync(cancellationToken));
                break;
        }
        sheet.Columns().AdjustToContents();
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"{type}.xlsx");
    }

    [HttpGet]
    public IActionResult Template(string type)
    {
        if (!ImportTypes.Contains(type, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { message = "Loại danh mục không hợp lệ." });
        var headers = type.ToLowerInvariant() switch
        {
            "faculties" => new[] { "Code", "Name", "Description", "IsActive" },
            "majors" => new[] { "Code", "Name", "FacultyCode", "Description", "IsActive" },
            "admission-years" => new[] { "Code", "Name", "EnrollmentYear", "IsActive" },
            "classes" => new[] { "Code", "Name", "MajorCode", "YearCode", "Description", "IsActive" },
            _ => []
        };
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Import");
        for (var index = 0; index < headers.Length; index++) sheet.Cell(1, index + 1).Value = headers[index];
        sheet.Columns().AdjustToContents();
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"mau-{type}.xlsx");
    }

    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(MaximumWorkbookLength)]
    public async Task<IActionResult> PreviewImport(string type, IFormFile? file, string mode = "insert", CancellationToken cancellationToken = default)
    {
        var parsed = await ParseAndValidateImportAsync(type, file, mode, cancellationToken);
        return parsed is IActionResult error ? error : Json(parsed);
    }

    [HttpPost, ValidateAntiForgeryToken, RequestSizeLimit(MaximumWorkbookLength)]
    public async Task<IActionResult> ConfirmImport(string type, IFormFile? file, string mode = "insert", CancellationToken cancellationToken = default)
    {
        var parsedResult = await ParseAndValidateImportAsync(type, file, mode, cancellationToken);
        if (parsedResult is IActionResult error) return error;
        var preview = (StructureImportPreviewVm)parsedResult!;
        if (preview.Rows.Count == 0) return BadRequest(new { message = "Tệp không có dòng dữ liệu." });
        if (preview.ErrorCount != 0)
            return Conflict(new { message = "Dữ liệu còn lỗi; chưa lưu dòng nào.", preview.Rows });

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await ApplyImportAsync(type, preview.Rows, mode, cancellationToken);
            db.AuditLogs.Add(new AuditLog
            {
                Action = "Import",
                EntityName = "AcademicCatalog",
                UserId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
                Details = $"Imported {preview.Rows.Count} rows for {type}."
            });
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Ok(new { message = $"Đã nhập {preview.Rows.Count} dòng.", imported = preview.Rows.Count });
        }
        catch (DbUpdateException exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            logger.LogWarning(exception, "Academic catalogue import failed for type {ImportType}", type);
            return Conflict(new { message = "Không lưu được dữ liệu do trùng mã hoặc quan hệ không hợp lệ; toàn bộ giao dịch đã hoàn tác." });
        }
    }

    private async Task<object?> ParseAndValidateImportAsync(string type, IFormFile? file, string mode, CancellationToken cancellationToken)
    {
        if (!ImportTypes.Contains(type, StringComparer.OrdinalIgnoreCase))
            return BadRequest(new { message = "Loại danh mục không hợp lệ." });
        if (!string.Equals(mode, "insert", StringComparison.OrdinalIgnoreCase)
            && !string.Equals(mode, "upsert", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "Chế độ nhập chỉ được là insert hoặc upsert." });
        if (file is null || file.Length == 0 || file.Length > MaximumWorkbookLength
            || !string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "Chọn một tệp .xlsx không rỗng, dung lượng tối đa 20 MB." });

        List<StructureImportRowVm> rows;
        try
        {
            await using var stream = file.OpenReadStream();
            using var workbook = new XLWorkbook(stream);
            var worksheet = workbook.Worksheets.FirstOrDefault();
            if (worksheet is null || worksheet.LastRowUsed() is null)
                return BadRequest(new { message = "Workbook không có worksheet hoặc dữ liệu." });
            rows = ParseImportRows(type, worksheet);
        }
        catch (InvalidDataException exception)
        {
            return BadRequest(new { message = $"Tệp Excel không hợp lệ: {exception.Message}" });
        }
        catch (OpenXmlPackageException exception)
        {
            return BadRequest(new { message = $"Không đọc được workbook: {exception.Message}" });
        }

        AddDuplicateRowErrors(rows);
        await ValidateImportReferencesAsync(type, rows, mode, cancellationToken);
        return new StructureImportPreviewVm { Type = type, Rows = rows };
    }

    private static List<StructureImportRowVm> ParseImportRows(string type, IXLWorksheet worksheet)
    {
        var headerRow = worksheet.FirstRowUsed()!.RowNumber();
        var headers = worksheet.Row(headerRow).CellsUsed()
            .ToDictionary(x => x.GetString().Trim(), x => x.Address.ColumnNumber, StringComparer.OrdinalIgnoreCase);
        var requiredHeaders = type.ToLowerInvariant() switch
        {
            "faculties" => new[] { "Code", "Name" },
            "majors" => new[] { "Code", "Name", "FacultyCode" },
            "admission-years" => new[] { "Code", "Name" },
            "classes" => new[] { "Code", "Name", "MajorCode", "YearCode" },
            _ => []
        };
        var missing = requiredHeaders.Where(x => !headers.ContainsKey(x)).ToList();
        if (missing.Count > 0)
            throw new InvalidDataException($"Thiếu cột bắt buộc: {string.Join(", ", missing)}.");

        string Cell(IXLRow row, string header) =>
            headers.TryGetValue(header, out var column) ? row.Cell(column).GetFormattedString().Trim() : "";

        var result = new List<StructureImportRowVm>();
        var lastRow = worksheet.LastRowUsed()!.RowNumber();
        for (var number = headerRow + 1; number <= lastRow; number++)
        {
            var row = worksheet.Row(number);
            var code = Cell(row, "Code");
            var name = Cell(row, "Name");
            if (string.IsNullOrWhiteSpace(code) && string.IsNullOrWhiteSpace(name)
                && row.CellsUsed().All(x => string.IsNullOrWhiteSpace(x.GetFormattedString())))
                continue;

            var errors = new List<string>();
            if (string.IsNullOrWhiteSpace(code)) errors.Add("Thiếu mã.");
            if (string.IsNullOrWhiteSpace(name)) errors.Add("Thiếu tên.");
            if (code.Length > (type.Equals("faculties", StringComparison.OrdinalIgnoreCase) || type.Equals("admission-years", StringComparison.OrdinalIgnoreCase) ? 20 : 30))
                errors.Add("Mã vượt quá độ dài cho phép.");
            if (name.Length > (type.Equals("majors", StringComparison.OrdinalIgnoreCase) || type.Equals("faculties", StringComparison.OrdinalIgnoreCase) ? 150 : 100))
                errors.Add("Tên vượt quá độ dài cho phép.");
            var enrollmentYearText = Cell(row, "EnrollmentYear");
            int? enrollmentYear = null;
            if (!string.IsNullOrWhiteSpace(enrollmentYearText))
            {
                if (!int.TryParse(enrollmentYearText, out var parsedYear) || parsedYear is < 1900 or > 2200)
                    errors.Add("EnrollmentYear phải là năm từ 1900 đến 2200.");
                else enrollmentYear = parsedYear;
            }
            var isActiveText = Cell(row, "IsActive");
            var isActive = true;
            if (!string.IsNullOrWhiteSpace(isActiveText)
                && !bool.TryParse(isActiveText, out isActive)
                && isActiveText is not "1" and not "0")
                errors.Add("IsActive phải là true/false hoặc 1/0.");
            else if (isActiveText == "1") isActive = true;
            else if (isActiveText == "0") isActive = false;
            var description = Cell(row, "Description");
            if (description.Length > 1000) errors.Add("Description vượt quá 1000 ký tự.");

            result.Add(new StructureImportRowVm
            {
                RowNumber = number,
                Code = code.ToUpperInvariant(),
                Name = name,
                FacultyCode = EmptyToNull(Cell(row, "FacultyCode"))?.ToUpperInvariant(),
                MajorCode = EmptyToNull(Cell(row, "MajorCode"))?.ToUpperInvariant(),
                YearCode = EmptyToNull(Cell(row, "YearCode"))?.ToUpperInvariant(),
                EnrollmentYear = enrollmentYear,
                Description = EmptyToNull(description),
                IsActive = isActive,
                Errors = errors
            });
        }
        return result;
    }

    private static void AddDuplicateRowErrors(IReadOnlyList<StructureImportRowVm> rows)
    {
        foreach (var group in rows.Where(x => x.Code.Length > 0).GroupBy(x => x.Code, StringComparer.OrdinalIgnoreCase).Where(x => x.Count() > 1))
            foreach (var row in group)
                row.Errors.Add($"Mã '{group.Key}' bị lặp trong tệp.");
    }

    private async Task ValidateImportReferencesAsync(string type, IReadOnlyList<StructureImportRowVm> rows, string mode, CancellationToken cancellationToken)
    {
        var upsert = string.Equals(mode, "upsert", StringComparison.OrdinalIgnoreCase);
        switch (type.ToLowerInvariant())
        {
            case "faculties":
                var facultyCodes = rows.Select(x => x.Code).Where(x => x.Length > 0).ToArray();
                var existingFaculties = await db.Faculties.Where(x => facultyCodes.Contains(x.Code)).Select(x => x.Code).ToListAsync(cancellationToken);
                foreach (var row in rows.Where(x => existingFaculties.Contains(x.Code, StringComparer.OrdinalIgnoreCase) && !upsert))
                    row.Errors.Add("Mã khoa đã tồn tại; chọn chế độ cập nhật để ghi đè.");
                break;
            case "majors":
                var majorCodes = rows.Select(x => x.Code).Where(x => x.Length > 0).ToArray();
                var existingMajors = await db.Majors.Where(x => majorCodes.Contains(x.MajorCode)).Select(x => x.MajorCode).ToListAsync(cancellationToken);
                var facultyReferences = rows.Select(x => x.FacultyCode).Where(x => x is not null).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                var knownFacultyCodes = await db.Faculties.Where(x => facultyReferences.Contains(x.Code)).Select(x => x.Code).ToListAsync(cancellationToken);
                foreach (var row in rows)
                {
                    if (existingMajors.Contains(row.Code, StringComparer.OrdinalIgnoreCase) && !upsert) row.Errors.Add("Mã ngành đã tồn tại; chọn chế độ cập nhật để ghi đè.");
                    if (row.FacultyCode is null || !knownFacultyCodes.Contains(row.FacultyCode, StringComparer.OrdinalIgnoreCase))
                        row.Errors.Add($"Không tìm thấy khoa có mã '{row.FacultyCode}'.");
                }
                break;
            case "admission-years":
                var yearCodes = rows.Select(x => x.Code).Where(x => x.Length > 0).ToArray();
                var existingYearCodes = await db.AdmissionYears.Where(x => yearCodes.Contains(x.YearCode)).Select(x => x.YearCode).ToListAsync(cancellationToken);
                foreach (var row in rows.Where(x => existingYearCodes.Contains(x.Code, StringComparer.OrdinalIgnoreCase) && !upsert))
                    row.Errors.Add("Mã khóa đã tồn tại; chọn chế độ cập nhật để ghi đè.");
                break;
            case "classes":
                var classCodes = rows.Select(x => x.Code).Where(x => x.Length > 0).ToArray();
                var existingClassCodes = await db.Classes.Where(x => classCodes.Contains(x.Code)).Select(x => x.Code).ToListAsync(cancellationToken);
                var majorReferences = rows.Select(x => x.MajorCode).Where(x => x is not null).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                var yearReferences = rows.Select(x => x.YearCode).Where(x => x is not null).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                var knownMajorCodes = await db.Majors.Where(x => majorReferences.Contains(x.MajorCode) && x.IsActive).Select(x => x.MajorCode).ToListAsync(cancellationToken);
                var knownYearCodes = await db.AdmissionYears.Where(x => yearReferences.Contains(x.YearCode) && x.IsActive).Select(x => x.YearCode).ToListAsync(cancellationToken);
                foreach (var row in rows)
                {
                    if (existingClassCodes.Contains(row.Code, StringComparer.OrdinalIgnoreCase) && !upsert) row.Errors.Add("Mã lớp đã tồn tại; chọn chế độ cập nhật để ghi đè.");
                    if (row.MajorCode is null || !knownMajorCodes.Contains(row.MajorCode, StringComparer.OrdinalIgnoreCase))
                        row.Errors.Add($"Không tìm thấy ngành đang hoạt động có mã '{row.MajorCode}'.");
                    if (row.YearCode is null || !knownYearCodes.Contains(row.YearCode, StringComparer.OrdinalIgnoreCase))
                        row.Errors.Add($"Không tìm thấy khóa đang hoạt động có mã '{row.YearCode}'.");
                }
                break;
        }
    }

    private async Task ApplyImportAsync(string type, IReadOnlyList<StructureImportRowVm> rows, string mode, CancellationToken cancellationToken)
    {
        var upsert = string.Equals(mode, "upsert", StringComparison.OrdinalIgnoreCase);
        switch (type.ToLowerInvariant())
        {
            case "faculties":
                var facultyCodes = rows.Select(x => x.Code).ToArray();
                var faculties = await db.Faculties.Where(x => facultyCodes.Contains(x.Code)).ToDictionaryAsync(x => x.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);
                foreach (var row in rows)
                {
                    if (!faculties.TryGetValue(row.Code, out var faculty))
                    {
                        faculty = new Faculty { Code = row.Code };
                        faculties.Add(row.Code, faculty);
                        db.Faculties.Add(faculty);
                    }
                    else if (!upsert) continue;
                    faculty.Name = row.Name;
                    faculty.Description = row.Description;
                    faculty.IsActive = row.IsActive;
                }
                break;
            case "majors":
                var majorCodes = rows.Select(x => x.Code).ToArray();
                var majors = await db.Majors.Where(x => majorCodes.Contains(x.MajorCode)).ToDictionaryAsync(x => x.MajorCode, StringComparer.OrdinalIgnoreCase, cancellationToken);
                var facultyCodesForRows = rows.Select(r => r.FacultyCode).Where(x => x is not null).ToArray();
                var facultyLookup = await db.Faculties.Where(x => facultyCodesForRows.Contains(x.Code)).ToDictionaryAsync(x => x.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);
                foreach (var row in rows)
                {
                    if (!majors.TryGetValue(row.Code, out var major))
                    {
                        major = new Major { MajorCode = row.Code };
                        majors.Add(row.Code, major);
                        db.Majors.Add(major);
                    }
                    else if (!upsert) continue;
                    major.MajorName = row.Name;
                    major.FacultyId = facultyLookup[row.FacultyCode!].Id;
                    major.Description = row.Description;
                    major.IsActive = row.IsActive;
                }
                break;
            case "admission-years":
                var yearCodes = rows.Select(x => x.Code).ToArray();
                var years = await db.AdmissionYears.Where(x => yearCodes.Contains(x.YearCode)).ToDictionaryAsync(x => x.YearCode, StringComparer.OrdinalIgnoreCase, cancellationToken);
                foreach (var row in rows)
                {
                    if (!years.TryGetValue(row.Code, out var year))
                    {
                        year = new AdmissionYear { YearCode = row.Code, IsSample = false };
                        years.Add(row.Code, year);
                        db.AdmissionYears.Add(year);
                    }
                    else if (!upsert) continue;
                    year.YearName = row.Name;
                    year.EnrollmentYear = row.EnrollmentYear;
                    year.IsActive = row.IsActive;
                }
                break;
            case "classes":
                var classCodes = rows.Select(x => x.Code).ToArray();
                var classes = await db.Classes.Where(x => classCodes.Contains(x.Code)).ToDictionaryAsync(x => x.Code, StringComparer.OrdinalIgnoreCase, cancellationToken);
                var majorReferenceCodes = rows.Select(x => x.MajorCode).ToArray();
                var yearReferenceCodes = rows.Select(x => x.YearCode).ToArray();
                var majorsByCode = await db.Majors.Where(x => majorReferenceCodes.Contains(x.MajorCode)).ToDictionaryAsync(x => x.MajorCode, StringComparer.OrdinalIgnoreCase, cancellationToken);
                var yearsByCode = await db.AdmissionYears.Where(x => yearReferenceCodes.Contains(x.YearCode)).ToDictionaryAsync(x => x.YearCode, StringComparer.OrdinalIgnoreCase, cancellationToken);
                foreach (var row in rows)
                {
                    if (!classes.TryGetValue(row.Code, out var classItem))
                    {
                        classItem = new StudentClass { Code = row.Code };
                        classes.Add(row.Code, classItem);
                        db.Classes.Add(classItem);
                    }
                    else if (!upsert) continue;
                    var major = majorsByCode[row.MajorCode!];
                    classItem.Name = row.Name;
                    classItem.MajorId = major.Id;
                    classItem.FacultyId = major.FacultyId;
                    classItem.AdmissionYearId = yearsByCode[row.YearCode!].Id;
                    classItem.Description = row.Description;
                    classItem.IsActive = row.IsActive;
                }
                break;
        }
    }

    private IActionResult MutationResponse(CatalogMutationResult result) =>
        StatusCode(result.StatusCode, new { message = result.Message, id = result.Id });

    private IActionResult ValidationErrors() => BadRequest(new
    {
        message = string.Join(" ", ModelState.Values.SelectMany(x => x.Errors).Select(x => x.ErrorMessage))
    });

    private static string? EmptyToNull(string value) => string.IsNullOrWhiteSpace(value) ? null : value;
}
