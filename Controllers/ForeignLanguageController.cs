using ClosedXML.Excel;
using _2627_2221050255_BaiThi.Data;
using _2627_2221050255_BaiThi.Models;
using _2627_2221050255_BaiThi.Services;
using _2627_2221050255_BaiThi.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace _2627_2221050255_BaiThi.Controllers;

[Authorize]
public sealed class ForeignLanguageController(
    ApplicationDbContext db,
    IStudentScopeService studentScope,
    IForeignLanguageEvaluationService evaluationService,
    ILogger<ForeignLanguageController> logger,
    UserManager<IdentityUser> userManager) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Index(string? search, int? facultyId, int? classId, int? enrollmentYear, EvaluationStatus? status, int page = 1, string sort = "studentNumber", CancellationToken cancellationToken = default)
    {
        page = Math.Max(1, page);
        var students = studentScope.ForUser(db.Students.AsNoTracking(), User);
        var latestEvaluations = LatestEvaluations();
        var query =
            from student in students
            join faculty in db.Faculties.AsNoTracking() on student.FacultyId equals faculty.Id
            join classItem in db.Classes.AsNoTracking() on student.ClassId equals classItem.Id into classJoin
            from classItem in classJoin.DefaultIfEmpty()
            join evaluation in latestEvaluations on student.Id equals evaluation.StudentId into evaluationJoin
            from evaluation in evaluationJoin.DefaultIfEmpty()
            select new StudentEvaluationRowVm
            {
                StudentId = student.Id,
                FacultyId = student.FacultyId,
                StudentNumber = student.StudentNumber,
                FullName = student.FullName,
                Faculty = faculty.Name,
                ClassId = student.ClassId,
                ClassName = classItem == null ? null : classItem.Name,
                MajorName = classItem == null || classItem.Major == null ? null : classItem.Major.MajorName,
                EnrollmentYear = student.EnrollmentYear,
                ProgramCode = student.ProgramCode,
                Status = evaluation == null ? null : evaluation.Status,
                EvaluatedAt = evaluation == null ? null : evaluation.EvaluatedAt
            };

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.StudentNumber.Contains(term) || x.FullName.Contains(term)
                || x.Faculty.Contains(term) || (x.ClassName != null && x.ClassName.Contains(term)));
        }
        if (facultyId.HasValue)
        {
            query = query.Where(x => x.FacultyId == facultyId);
        }
        if (classId.HasValue) query = query.Where(x => x.ClassId == classId);
        if (enrollmentYear.HasValue) query = query.Where(x => x.EnrollmentYear == enrollmentYear);
        if (status.HasValue)
        {
            query = status == EvaluationStatus.NotMet
                ? query.Where(x => x.Status == EvaluationStatus.NotMet || x.Status == null)
                : query.Where(x => x.Status == status);
        }

        query = sort switch
        {
            "name" => query.OrderBy(x => x.FullName).ThenBy(x => x.StudentNumber),
            "faculty" => query.OrderBy(x => x.Faculty).ThenBy(x => x.StudentNumber),
            "year" => query.OrderByDescending(x => x.EnrollmentYear).ThenBy(x => x.StudentNumber),
            "status" => query.OrderBy(x => x.Status).ThenBy(x => x.StudentNumber),
            _ => query.OrderBy(x => x.StudentNumber)
        };

        var total = await query.CountAsync(cancellationToken);
        var rows = await query.Skip((page - 1) * 20).Take(20).ToListAsync(cancellationToken);
        var all = studentScope.ForUser(db.Students.AsNoTracking(), User);
        var allCount = await all.CountAsync(cancellationToken);
        var latestPerStudent = from evaluation in latestEvaluations
                               join student in all on evaluation.StudentId equals student.Id
                               select evaluation;
        var counts = await latestPerStudent.GroupBy(x => x.Status).Select(g => new { Status = g.Key, Count = g.Count() }).ToListAsync(cancellationToken);
        var faculties = await (User.IsInRole("Admin") || User.IsInRole("TrainingOffice") || User.IsInRole("LanguageCenter")
                ? db.Faculties.AsNoTracking()
                : db.Faculties.AsNoTracking().Where(f => students.Any(s => s.FacultyId == f.Id)))
            .OrderBy(x => x.Name).ToListAsync(cancellationToken);
        var classes = await db.Classes.AsNoTracking().Where(x => students.Any(s => s.ClassId == x.Id))
            .OrderBy(x => x.Name).ToListAsync(cancellationToken);

        return View(new ForeignLanguageIndexVm
        {
            Search = search,
            FacultyId = facultyId,
            ClassId = classId,
            EnrollmentYear = enrollmentYear,
            Status = status,
            Page = page,
            TotalRows = total,
            TotalStudents = allCount,
            MetCount = counts.Where(x => x.Status == EvaluationStatus.Met || x.Status == EvaluationStatus.Exempt).Sum(x => x.Count),
            NotMetCount = counts.Where(x => x.Status == EvaluationStatus.NotMet).Sum(x => x.Count) + allCount - counts.Sum(x => x.Count),
            PendingCount = counts.Where(x => x.Status == EvaluationStatus.PendingVerification).Sum(x => x.Count),
            Rows = rows,
            Faculties = faculties,
            Classes = classes
        });
    }

    [HttpGet]
    [Authorize(Policy = "ManageLanguageStandards")]
    public async Task<IActionResult> Standards(string? search, int page = 1, string sort = "date", CancellationToken cancellationToken = default)
    {
        var query = db.ForeignLanguageStandards.AsNoTracking().Include(x => x.Details).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Code.Contains(term) || x.Name.Contains(term) || x.ProgramCode.Contains(term));
        }
        var total = await query.CountAsync(cancellationToken);
        query = sort switch
        {
            "name" => query.OrderBy(x => x.Name).ThenBy(x => x.Version),
            "code" => query.OrderBy(x => x.Code).ThenByDescending(x => x.Version),
            _ => query.OrderByDescending(x => x.EffectiveFrom).ThenBy(x => x.Code)
        };
        var rows = await query
            .Skip((Math.Max(1, page) - 1) * 20).Take(20)
            .Select(x => new
            {
                x.Id, x.Code, x.Name, x.LanguageType, x.RequiredLevel, x.ProgramCode,
                x.EnrollmentYearFrom, x.EnrollmentYearTo, x.Version, x.EffectiveFrom,
                x.EffectiveTo, x.ReferenceDocument, x.IsActive,
                Details = x.Details.Select(d => new { d.Id, d.CertificateType, d.TestFormat, d.EquivalentLevel })
            }).ToListAsync(cancellationToken);
        return Json(new { total, rows });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageLanguageStandards")]
    public async Task<IActionResult> SaveStandard(StandardEditVm model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationErrors();
        if (await db.ForeignLanguageStandards.AnyAsync(x => x.Code == model.Code && x.Version == model.Version && x.Id != model.Id, cancellationToken))
            return Conflict(new { message = "Mã chuẩn và phiên bản đã tồn tại." });

        ForeignLanguageStandard entity;
        if (model.Id.HasValue)
        {
            entity = await db.ForeignLanguageStandards.FindAsync([model.Id.Value], cancellationToken)
                ?? throw new KeyNotFoundException("Không tìm thấy chuẩn ngoại ngữ.");
            if (await db.ForeignLanguageEvaluations.AnyAsync(x => x.StandardId == entity.Id, cancellationToken)
                || await db.StudentForeignLanguageResults.AnyAsync(x => x.StandardDetail.StandardId == entity.Id, cancellationToken)
                || await db.ForeignLanguageCertificates.AnyAsync(x => x.StandardDetail.StandardId == entity.Id, cancellationToken))
                return Conflict(new { message = "Chuẩn đã được dùng để xét; hãy tạo phiên bản mới để bảo toàn lịch sử." });
        }
        else
        {
            entity = new ForeignLanguageStandard();
            db.ForeignLanguageStandards.Add(entity);
        }

        entity.Code = model.Code.Trim();
        entity.Name = model.Name.Trim();
        entity.LanguageType = model.LanguageType.Trim();
        entity.RequiredLevel = model.RequiredLevel.Trim();
        entity.ProgramCode = model.ProgramCode.Trim();
        entity.EnrollmentYearFrom = model.EnrollmentYearFrom;
        entity.EnrollmentYearTo = model.EnrollmentYearTo;
        entity.Version = model.Version;
        entity.EffectiveFrom = model.EffectiveFrom;
        entity.EffectiveTo = model.EffectiveTo;
        entity.ReferenceDocument = model.ReferenceDocument?.Trim();
        entity.IsActive = model.IsActive;
        await AddAuditAsync(model.Id.HasValue ? "Update" : "Create", entity, cancellationToken);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            logger.LogWarning(exception, "Could not save foreign language standard {Code} version {Version}", model.Code, model.Version);
            return Conflict(new { message = "Không thể lưu chuẩn; hãy kiểm tra mã, phiên bản và dữ liệu liên quan." });
        }
        return Ok(new { message = "Đã lưu chuẩn ngoại ngữ.", id = entity.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageLanguageStandards")]
    public async Task<IActionResult> DeleteStandard(int id, CancellationToken cancellationToken)
    {
        var entity = await db.ForeignLanguageStandards.Include(x => x.Details).SingleOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null) return NotFound();
        var hasHistory = await db.ForeignLanguageEvaluations.AnyAsync(x => x.StandardId == id, cancellationToken)
            || await db.StudentForeignLanguageResults.AnyAsync(x => x.StandardDetail.StandardId == id, cancellationToken)
            || await db.ForeignLanguageCertificates.AnyAsync(x => x.StandardDetail.StandardId == id, cancellationToken);
        if (hasHistory)
        {
            entity.IsActive = false;
            await AddAuditAsync("Deactivate", entity, cancellationToken);
        }
        else
        {
            db.ForeignLanguageStandards.Remove(entity);
            await db.AuditLogs.AddAsync(CreateAudit("Delete", entity.GetType().Name, id.ToString()), cancellationToken);
        }
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Đã xử lý chuẩn ngoại ngữ." });
    }

    [HttpGet]
    [Authorize(Policy = "ManageLanguageStandards")]
    public async Task<IActionResult> DetailsForStandard(int standardId, CancellationToken cancellationToken)
    {
        var rows = await db.ForeignLanguageStandardDetails.AsNoTracking().Where(x => x.StandardId == standardId)
            .OrderBy(x => x.CertificateType).ThenBy(x => x.TestFormat).ToListAsync(cancellationToken);
        return Json(rows);
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageLanguageStandards")]
    public async Task<IActionResult> SaveStandardDetail(StandardDetailEditVm model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationErrors();
        var standardExists = await db.ForeignLanguageStandards.AnyAsync(x => x.Id == model.StandardId, cancellationToken);
        if (!standardExists) return BadRequest(new { message = "Chuẩn ngoại ngữ không tồn tại." });
        ForeignLanguageStandardDetail entity;
        if (model.Id.HasValue)
        {
            entity = await db.ForeignLanguageStandardDetails.FindAsync([model.Id.Value], cancellationToken)
                ?? throw new KeyNotFoundException("Không tìm thấy điều kiện chuẩn.");
            if (entity.StandardId != model.StandardId) return BadRequest(new { message = "Điều kiện không thuộc chuẩn đã chọn." });
            if (await db.StudentForeignLanguageResults.AnyAsync(x => x.StandardDetailId == entity.Id && !x.IsVoided, cancellationToken)
                || await db.ForeignLanguageCertificates.AnyAsync(x => x.StandardDetailId == entity.Id && !x.IsVoided, cancellationToken))
                return Conflict(new { message = "Điều kiện đã được dùng; không thể thay đổi để bảo toàn kết quả lịch sử." });
        }
        else
        {
            entity = new ForeignLanguageStandardDetail { StandardId = model.StandardId };
            db.ForeignLanguageStandardDetails.Add(entity);
        }
        entity.CertificateType = model.CertificateType.Trim();
        entity.TestFormat = model.TestFormat.Trim();
        entity.EquivalentLevel = model.EquivalentLevel.Trim();
        entity.MinimumTotalScore = model.MinimumTotalScore;
        entity.MinimumListeningScore = model.MinimumListeningScore;
        entity.MinimumSpeakingScore = model.MinimumSpeakingScore;
        entity.MinimumReadingScore = model.MinimumReadingScore;
        entity.MinimumWritingScore = model.MinimumWritingScore;
        entity.MaximumScore = model.MaximumScore;
        await AddAuditAsync(model.Id.HasValue ? "Update" : "Create", entity, cancellationToken);
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException exception)
        {
            logger.LogWarning(exception, "Could not save standard detail for {StandardId}", model.StandardId);
            return Conflict(new { message = "Loại chứng chỉ/hình thức kiểm tra này đã có trong chuẩn." });
        }
        return Ok(new { message = "Đã lưu điều kiện và thang điểm.", id = entity.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageLanguageStandards")]
    public async Task<IActionResult> DeleteStandardDetail(int id, CancellationToken cancellationToken)
    {
        var entity = await db.ForeignLanguageStandardDetails.FindAsync([id], cancellationToken);
        if (entity is null) return NotFound();
        if (await db.StudentForeignLanguageResults.AnyAsync(x => x.StandardDetailId == id, cancellationToken)
            || await db.ForeignLanguageCertificates.AnyAsync(x => x.StandardDetailId == id, cancellationToken))
            return Conflict(new { message = "Điều kiện đã có dữ liệu; không thể xóa." });
        db.ForeignLanguageStandardDetails.Remove(entity);
        await AddAuditAsync("Delete", entity, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Đã xóa điều kiện chuẩn." });
    }

    [HttpGet]
    [Authorize(Policy = "ManageLanguageRecords")]
    public async Task<IActionResult> Exams(string? search, int page = 1, string sort = "date", CancellationToken cancellationToken = default)
    {
        var query = db.ForeignLanguageExams.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x => x.Name.Contains(search.Trim()) || x.Format.Contains(search.Trim()));
        var total = await query.CountAsync(cancellationToken);
        query = sort switch
        {
            "name" => query.OrderBy(x => x.Name),
            "status" => query.OrderBy(x => x.Status).ThenByDescending(x => x.ExamDate),
            _ => query.OrderByDescending(x => x.ExamDate)
        };
        var rows = await query.Skip((Math.Max(page, 1) - 1) * 20).Take(20)
            .Select(x => new { x.Id, x.Name, x.ExamDate, x.Format, x.Status, x.Location, ParticipantCount = x.Results.Count(r => !r.IsVoided) })
            .ToListAsync(cancellationToken);
        return Json(new { total, rows });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageLanguageRecords")]
    public async Task<IActionResult> SaveExam(ExamEditVm model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationErrors();
        ForeignLanguageExam entity;
        if (model.Id.HasValue)
        {
            entity = await db.ForeignLanguageExams.FindAsync([model.Id.Value], cancellationToken)
                ?? throw new KeyNotFoundException("Không tìm thấy đợt thi.");
        }
        else
        {
            entity = new ForeignLanguageExam();
            db.ForeignLanguageExams.Add(entity);
        }
        entity.Name = model.Name.Trim();
        entity.ExamDate = model.ExamDate;
        entity.Format = model.Format.Trim();
        entity.Status = model.Status;
        entity.Location = model.Location?.Trim();
        await AddAuditAsync(model.Id.HasValue ? "Update" : "Create", entity, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Đã lưu đợt thi.", id = entity.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageLanguageRecords")]
    public async Task<IActionResult> DeleteExam(int id, CancellationToken cancellationToken)
    {
        var entity = await db.ForeignLanguageExams.FindAsync([id], cancellationToken);
        if (entity is null) return NotFound();
        if (await db.StudentForeignLanguageResults.AnyAsync(x => x.ExamId == id, cancellationToken))
            return Conflict(new { message = "Đợt thi đã có kết quả; hãy chuyển trạng thái sang Cancelled thay vì xóa." });
        db.ForeignLanguageExams.Remove(entity);
        await AddAuditAsync("Delete", entity, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Đã xóa đợt thi." });
    }

    [HttpGet]
    [Authorize(Policy = "ManageLanguageRecords")]
    public async Task<IActionResult> Students(string? search, int page = 1, string sort = "number", CancellationToken cancellationToken = default)
    {
        var query = studentScope.ForUser(db.Students.AsNoTracking(), User).Include(x => x.Faculty).Include(x => x.Class).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.StudentNumber.Contains(term) || x.FullName.Contains(term) || x.ProgramCode.Contains(term));
        }
        var total = await query.CountAsync(cancellationToken);
        query = sort switch
        {
            "name" => query.OrderBy(x => x.FullName).ThenBy(x => x.StudentNumber),
            "year" => query.OrderByDescending(x => x.EnrollmentYear).ThenBy(x => x.StudentNumber),
            _ => query.OrderBy(x => x.StudentNumber)
        };
        var rows = await query.Skip((Math.Max(page, 1) - 1) * 20).Take(20)
            .Select(x => new { x.Id, x.StudentNumber, x.FullName, x.EnrollmentYear, x.ProgramCode, Faculty = x.Faculty.Name, Class = x.Class == null ? null : x.Class.Name })
            .ToListAsync(cancellationToken);
        return Json(new { total, rows });
    }

    [HttpGet]
    [Authorize(Policy = "ManageAcademicStructure")]
    public async Task<IActionResult> Faculties(string? search, int page = 1, CancellationToken cancellationToken = default)
    {
        var query = db.Faculties.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(x => x.Code.Contains(search.Trim()) || x.Name.Contains(search.Trim()));
        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(x => x.Name).Skip((Math.Max(1, page) - 1) * 20).Take(20)
            .Select(x => new { x.Id, x.Code, x.Name, StudentCount = x.Students.Count, ClassCount = x.Classes.Count })
            .ToListAsync(cancellationToken);
        return Json(new { total, rows });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageAcademicStructure")]
    public async Task<IActionResult> SaveFaculty(FacultyEditVm model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationErrors();
        Faculty entity;
        if (model.Id.HasValue)
        {
            entity = await db.Faculties.FindAsync([model.Id.Value], cancellationToken)
                ?? throw new KeyNotFoundException("Không tìm thấy khoa.");
        }
        else
        {
            entity = new Faculty();
            db.Faculties.Add(entity);
        }
        entity.Code = model.Code.Trim();
        entity.Name = model.Name.Trim();
        await AddAuditAsync(model.Id.HasValue ? "Update" : "Create", entity, cancellationToken);
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException exception)
        {
            logger.LogWarning(exception, "Could not save faculty {Code}", model.Code);
            return Conflict(new { message = "Mã khoa đã tồn tại hoặc dữ liệu không hợp lệ." });
        }
        return Ok(new { message = "Đã lưu khoa." });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageAcademicStructure")]
    public async Task<IActionResult> DeleteFaculty(int id, CancellationToken cancellationToken)
    {
        var entity = await db.Faculties.FindAsync([id], cancellationToken);
        if (entity is null) return NotFound();
        if (await db.Students.AnyAsync(x => x.FacultyId == id, cancellationToken)
            || await db.Classes.AnyAsync(x => x.FacultyId == id, cancellationToken))
            return Conflict(new { message = "Khoa đã có sinh viên hoặc lớp; không thể xóa." });
        db.Faculties.Remove(entity);
        await AddAuditAsync("Delete", entity, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Đã xóa khoa." });
    }

    [HttpGet]
    [Authorize(Policy = "ManageAcademicStructure")]
    public async Task<IActionResult> Classes(string? search, int? facultyId, int page = 1, CancellationToken cancellationToken = default)
    {
        var query = db.Classes.AsNoTracking().Include(x => x.Faculty).AsQueryable();
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Code.Contains(term) || x.Name.Contains(term));
        }
        if (facultyId.HasValue) query = query.Where(x => x.FacultyId == facultyId);
        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(x => x.Name).Skip((Math.Max(1, page) - 1) * 20).Take(20)
            .Select(x => new { x.Id, x.Code, x.Name, x.FacultyId, Faculty = x.Faculty.Name, StudentCount = x.Students.Count })
            .ToListAsync(cancellationToken);
        return Json(new { total, rows });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageAcademicStructure")]
    public async Task<IActionResult> SaveClass(ClassEditVm model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationErrors();
        if (!await db.Faculties.AnyAsync(x => x.Id == model.FacultyId, cancellationToken))
            return BadRequest(new { message = "Khoa không tồn tại." });
        StudentClass entity;
        if (model.Id.HasValue)
        {
            entity = await db.Classes.FindAsync([model.Id.Value], cancellationToken)
                ?? throw new KeyNotFoundException("Không tìm thấy lớp.");
        }
        else
        {
            entity = new StudentClass();
            db.Classes.Add(entity);
        }
        if (entity.MajorId.HasValue
            && !await db.Majors.AnyAsync(x => x.Id == entity.MajorId && x.FacultyId == model.FacultyId, cancellationToken))
            return BadRequest(new { message = "Lớp đã được chuẩn hóa; hãy thay đổi khoa/ngành trong Danh mục đào tạo." });
        entity.Code = model.Code.Trim();
        entity.Name = model.Name.Trim();
        entity.FacultyId = entity.MajorId.HasValue
            ? await db.Majors.Where(x => x.Id == entity.MajorId).Select(x => x.FacultyId).SingleAsync(cancellationToken)
            : model.FacultyId;
        await AddAuditAsync(model.Id.HasValue ? "Update" : "Create", entity, cancellationToken);
        try { await db.SaveChangesAsync(cancellationToken); }
        catch (DbUpdateException exception)
        {
            logger.LogWarning(exception, "Could not save class {Code}", model.Code);
            return Conflict(new { message = "Mã lớp đã tồn tại hoặc dữ liệu không hợp lệ." });
        }
        return Ok(new { message = "Đã lưu lớp." });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageAcademicStructure")]
    public async Task<IActionResult> DeleteClass(int id, CancellationToken cancellationToken)
    {
        var entity = await db.Classes.FindAsync([id], cancellationToken);
        if (entity is null) return NotFound();
        if (await db.Students.AnyAsync(x => x.ClassId == id, cancellationToken))
            return Conflict(new { message = "Lớp đã có sinh viên; không thể xóa." });
        db.Classes.Remove(entity);
        await AddAuditAsync("Delete", entity, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Đã xóa lớp." });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageLanguageRecords")]
    public async Task<IActionResult> SaveStudent(StudentEditVm model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationErrors();
        if (model.Id.HasValue && !await studentScope.ForUser(db.Students, User).AnyAsync(x => x.Id == model.Id, cancellationToken))
            return Forbid();
        if ((User.IsInRole("Faculty") || User.IsInRole("Lecturer"))
            && (!int.TryParse(User.FindFirstValue("facultyId"), out var scopedFacultyId) || scopedFacultyId != model.FacultyId))
            return Forbid();
        if (!await db.Faculties.AnyAsync(x => x.Id == model.FacultyId, cancellationToken))
            return BadRequest(new { message = "Khoa không tồn tại." });
        var classItem = model.ClassId.HasValue
            ? await db.Classes.Include(x => x.Major).Include(x => x.AdmissionYear)
                .SingleOrDefaultAsync(x => x.Id == model.ClassId, cancellationToken)
            : null;
        var classFacultyId = classItem?.Major?.FacultyId ?? classItem?.FacultyId;
        if (model.ClassId.HasValue && (classItem is null || classFacultyId != model.FacultyId))
            return BadRequest(new { message = "Lớp không thuộc khoa đã chọn." });
        if (classItem?.Major is not null && classItem.Major.FacultyId != classItem.FacultyId)
            return Conflict(new { message = "Dữ liệu lớp không nhất quán với khoa quản lý ngành." });

        Student entity;
        if (model.Id.HasValue)
        {
            entity = await db.Students.FindAsync([model.Id.Value], cancellationToken)
                ?? throw new KeyNotFoundException("Không tìm thấy sinh viên.");
        }
        else
        {
            entity = new Student();
            db.Students.Add(entity);
        }
        entity.StudentNumber = model.StudentNumber.Trim();
        entity.FullName = model.FullName.Trim();
        entity.EnrollmentYear = classItem?.AdmissionYear?.EnrollmentYear ?? model.EnrollmentYear;
        entity.ProgramCode = classItem?.Major?.MajorCode ?? model.ProgramCode.Trim();
        entity.FacultyId = classItem?.Major?.FacultyId ?? model.FacultyId;
        entity.ClassId = model.ClassId;
        if (User.IsInRole("Admin"))
        {
            if (!string.IsNullOrWhiteSpace(model.IdentityUserId)
                && await userManager.FindByIdAsync(model.IdentityUserId) is null)
                return BadRequest(new { message = "Identity user không tồn tại." });
            entity.IdentityUserId = string.IsNullOrWhiteSpace(model.IdentityUserId) ? null : model.IdentityUserId.Trim();
        }
        await AddAuditAsync(model.Id.HasValue ? "Update" : "Create", entity, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await evaluationService.EvaluateStudentAsync(entity.Id, userManager.GetUserId(User), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            logger.LogWarning(exception, "Could not save student {StudentNumber}", model.StudentNumber);
            return Conflict(new { message = "Mã sinh viên đã tồn tại hoặc dữ liệu không hợp lệ." });
        }
        return Ok(new { message = "Đã lưu sinh viên.", id = entity.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageLanguageRecords")]
    public async Task<IActionResult> DeleteStudent(int id, CancellationToken cancellationToken)
    {
        var entity = await db.Students.FindAsync([id], cancellationToken);
        if (entity is null) return NotFound();
        if (!await studentScope.ForUser(db.Students, User).AnyAsync(x => x.Id == id, cancellationToken))
            return Forbid();
        if (await db.StudentForeignLanguageResults.AnyAsync(x => x.StudentId == id)
            || await db.ForeignLanguageCertificates.AnyAsync(x => x.StudentId == id)
            || await db.ForeignLanguageExemptions.AnyAsync(x => x.StudentId == id)
            || await db.ForeignLanguageEvaluations.AnyAsync(x => x.StudentId == id))
            return Conflict(new { message = "Sinh viên đã có hồ sơ ngoại ngữ; không thể xóa dữ liệu lịch sử." });
        db.Students.Remove(entity);
        await AddAuditAsync("Delete", entity, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return Ok(new { message = "Đã xóa sinh viên." });
    }

    [HttpGet]
    public async Task<IActionResult> Lookup(CancellationToken cancellationToken)
    {
        var students = await studentScope.ForUser(db.Students.AsNoTracking(), User)
            .OrderBy(x => x.StudentNumber).Select(x => new { x.Id, x.StudentNumber, x.FullName }).ToListAsync(cancellationToken);
        var exams = await db.ForeignLanguageExams.AsNoTracking().OrderByDescending(x => x.ExamDate)
            .Select(x => new { x.Id, x.Name, x.ExamDate, x.Format, Status = x.Status.ToString() }).ToListAsync(cancellationToken);
        var details = await db.ForeignLanguageStandardDetails.AsNoTracking().Include(x => x.Standard)
            .Where(x => x.Standard.IsActive).OrderBy(x => x.Standard.Code).ThenBy(x => x.CertificateType)
            .Select(x => new { x.Id, x.StandardId, Standard = x.Standard.Code + " - " + x.Standard.Name, x.CertificateType, x.TestFormat, x.EquivalentLevel })
            .ToListAsync(cancellationToken);
        var standards = await db.ForeignLanguageStandards.AsNoTracking().Where(x => x.IsActive).OrderBy(x => x.Code)
            .Select(x => new { x.Id, x.Code, x.Name }).ToListAsync(cancellationToken);
        var faculties = await db.Faculties.AsNoTracking().OrderBy(x => x.Name).Select(x => new { x.Id, x.Name }).ToListAsync(cancellationToken);
        var classes = await db.Classes.AsNoTracking().OrderBy(x => x.Name)
            .Select(x => new
            {
                x.Id,
                x.FacultyId,
                FacultyIdFromMajor = x.Major == null ? x.FacultyId : x.Major.FacultyId,
                x.Name,
                MajorCode = x.Major == null ? null : x.Major.MajorCode,
                MajorName = x.Major == null ? null : x.Major.MajorName,
                AdmissionYear = x.AdmissionYear == null ? null : x.AdmissionYear.EnrollmentYear
            }).ToListAsync(cancellationToken);
        return Json(new { students, exams, details, standards, faculties, classes });
    }

    [HttpGet]
    [Authorize(Policy = "ManageLanguageRecords")]
    public async Task<IActionResult> EditData(string kind, int id, CancellationToken cancellationToken)
    {
        switch (kind.ToLowerInvariant())
        {
            case "standard":
                return await db.ForeignLanguageStandards.AsNoTracking().Where(x => x.Id == id)
                    .Select(x => new
                    {
                        x.Id, x.Code, x.Name, x.LanguageType, x.RequiredLevel, x.ProgramCode,
                        x.EnrollmentYearFrom, x.EnrollmentYearTo, x.Version, x.EffectiveFrom,
                        x.EffectiveTo, x.ReferenceDocument, x.IsActive
                    }).FirstOrDefaultAsync(cancellationToken) is { } standard ? Json(standard) : NotFound();
            case "detail":
                return await db.ForeignLanguageStandardDetails.AsNoTracking().Where(x => x.Id == id)
                    .Select(x => new
                    {
                        x.Id, x.StandardId, x.CertificateType, x.TestFormat, x.EquivalentLevel,
                        x.MinimumTotalScore, x.MinimumListeningScore, x.MinimumSpeakingScore,
                        x.MinimumReadingScore, x.MinimumWritingScore, x.MaximumScore
                    }).FirstOrDefaultAsync(cancellationToken) is { } detail ? Json(detail) : NotFound();
            case "exam":
                return await db.ForeignLanguageExams.AsNoTracking().Where(x => x.Id == id)
                    .Select(x => new { x.Id, x.Name, x.ExamDate, x.Format, x.Status, x.Location })
                    .FirstOrDefaultAsync(cancellationToken) is { } exam ? Json(exam) : NotFound();
            case "student":
                return await studentScope.ForUser(db.Students.AsNoTracking(), User).Where(x => x.Id == id)
                    .Select(x => new { x.Id, x.StudentNumber, x.FullName, x.EnrollmentYear, x.ProgramCode, x.FacultyId, x.ClassId, x.IdentityUserId })
                    .FirstOrDefaultAsync(cancellationToken) is { } student ? Json(student) : NotFound();
            case "faculty":
                return await db.Faculties.AsNoTracking().Where(x => x.Id == id)
                    .Select(x => new { x.Id, x.Code, x.Name })
                    .FirstOrDefaultAsync(cancellationToken) is { } faculty ? Json(faculty) : NotFound();
            case "class":
                return await db.Classes.AsNoTracking().Where(x => x.Id == id)
                    .Select(x => new
                    {
                        x.Id, x.Code, x.Name,
                        FacultyId = x.Major == null ? x.FacultyId : x.Major.FacultyId
                    })
                    .FirstOrDefaultAsync(cancellationToken) is { } classItem ? Json(classItem) : NotFound();
            default:
                return BadRequest(new { message = "Loại dữ liệu không hợp lệ." });
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageLanguageRecords")]
    public async Task<IActionResult> Evaluate(int studentId, CancellationToken cancellationToken)
    {
        if (!await studentScope.ForUser(db.Students, User).AnyAsync(x => x.Id == studentId, cancellationToken))
            return Forbid();
        var rows = await evaluationService.EvaluateStudentAsync(studentId, userManager.GetUserId(User), cancellationToken);
        return Ok(new { message = "Đã xét chuẩn và lưu lịch sử.", rows = rows.Select(x => new { x.StandardId, Status = x.Status.ToString(), x.Explanation, x.EvaluatedAt }) });
    }

    [HttpGet]
    [Authorize(Policy = "ManageLanguageRecords")]
    public async Task<IActionResult> Export(string? search, int? facultyId, int? classId, int? enrollmentYear, EvaluationStatus? status, CancellationToken cancellationToken)
    {
        var students = studentScope.ForUser(db.Students.AsNoTracking(), User);
        var evaluations = LatestEvaluations();
        var query = from student in students
                    join faculty in db.Faculties.AsNoTracking() on student.FacultyId equals faculty.Id
                    join classItem in db.Classes.AsNoTracking() on student.ClassId equals classItem.Id into classes
                    from classItem in classes.DefaultIfEmpty()
                    join evaluation in evaluations on student.Id equals evaluation.StudentId into evals
                    from evaluation in evals.DefaultIfEmpty()
                    select new { student, faculty, classItem, evaluation };
        if (facultyId.HasValue) query = query.Where(x => x.student.FacultyId == facultyId);
        if (classId.HasValue) query = query.Where(x => x.student.ClassId == classId);
        if (enrollmentYear.HasValue) query = query.Where(x => x.student.EnrollmentYear == enrollmentYear);
        if (status.HasValue)
            query = status == EvaluationStatus.NotMet
                ? query.Where(x => x.evaluation == null || x.evaluation.Status == EvaluationStatus.NotMet)
                : query.Where(x => x.evaluation != null && x.evaluation.Status == status);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.student.StudentNumber.Contains(term) || x.student.FullName.Contains(term));
        }

        var rows = await query.OrderBy(x => x.student.StudentNumber).ToListAsync(cancellationToken);
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Ngoai ngu");
        var headers = new[] { "Mã sinh viên", "Họ tên", "Khoa", "Ngành", "Lớp", "Khóa", "Chương trình", "Trạng thái", "Thời điểm xét" };
        for (var i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
        for (var i = 0; i < rows.Count; i++)
        {
            var row = rows[i];
            sheet.Cell(i + 2, 1).Value = row.student.StudentNumber;
            sheet.Cell(i + 2, 2).Value = row.student.FullName;
            sheet.Cell(i + 2, 3).Value = row.faculty.Name;
            sheet.Cell(i + 2, 4).Value = row.classItem?.Major?.MajorName ?? "";
            sheet.Cell(i + 2, 5).Value = row.classItem?.Name ?? "";
            sheet.Cell(i + 2, 6).Value = row.student.EnrollmentYear;
            sheet.Cell(i + 2, 7).Value = row.student.ProgramCode;
            sheet.Cell(i + 2, 8).Value = row.evaluation?.Status.ToString() ?? "Chưa xét";
            if (row.evaluation is not null) sheet.Cell(i + 2, 9).Value = row.evaluation.EvaluatedAt.UtcDateTime;
        }
        sheet.Columns().AdjustToContents();
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "bao-cao-chuan-ngoai-ngu.xlsx");
    }

    [HttpGet]
    [Authorize(Policy = "ManageLanguageRecords")]
    public async Task<IActionResult> Statistics(CancellationToken cancellationToken)
    {
        var students = studentScope.ForUser(db.Students.AsNoTracking(), User);
        var rosterQuery =
            from student in students
            join faculty in db.Faculties.AsNoTracking() on student.FacultyId equals faculty.Id
            join classItem in db.Classes.AsNoTracking() on student.ClassId equals classItem.Id into classes
            from classItem in classes.DefaultIfEmpty()
            select new
            {
                student.Id,
                student.EnrollmentYear,
                FacultyId = faculty.Id,
                FacultyName = faculty.Name,
                ClassId = student.ClassId,
                ClassName = classItem == null ? "Chưa xếp lớp" : classItem.Name,
                MajorName = classItem == null || classItem.Major == null ? "Chưa gán ngành" : classItem.Major.MajorName,
            };

        var roster = await rosterQuery.ToListAsync(cancellationToken);
        var studentIds = roster.Select(x => x.Id).ToArray();
        var evaluationByStudent = await LatestEvaluations()
            .Where(x => studentIds.Contains(x.StudentId))
            .ToDictionaryAsync(x => x.StudentId, x => x.Status, cancellationToken);
        var studentsWithStatus = roster.Select(x => new
        {
            x.EnrollmentYear,
            x.FacultyId,
            x.FacultyName,
            x.ClassId,
            x.ClassName,
            x.MajorName,
            Status = evaluationByStudent.TryGetValue(x.Id, out var status) ? status : EvaluationStatus.NotMet
        }).ToList();
        var facultyRates = studentsWithStatus.GroupBy(x => new { x.FacultyId, x.FacultyName })
            .Select(g => new LanguageRateVm
            {
                Name = g.Key.FacultyName,
                Total = g.Count(),
                Met = g.Count(x => x.Status == EvaluationStatus.Met || x.Status == EvaluationStatus.Exempt),
                Pending = g.Count(x => x.Status == EvaluationStatus.PendingVerification)
            }).OrderBy(x => x.Name).ToList();
        var yearRates = studentsWithStatus.GroupBy(x => x.EnrollmentYear)
            .Select(g => new LanguageRateVm
            {
                Name = g.Key.ToString(),
                Total = g.Count(),
                Met = g.Count(x => x.Status == EvaluationStatus.Met || x.Status == EvaluationStatus.Exempt),
                Pending = g.Count(x => x.Status == EvaluationStatus.PendingVerification)
            }).OrderBy(x => x.Name).ToList();
        var majorRates = studentsWithStatus.GroupBy(x => x.MajorName)
            .Select(g => new LanguageRateVm
            {
                Name = g.Key,
                Total = g.Count(),
                Met = g.Count(x => x.Status == EvaluationStatus.Met || x.Status == EvaluationStatus.Exempt),
                Pending = g.Count(x => x.Status == EvaluationStatus.PendingVerification)
            }).OrderBy(x => x.Name).ToList();
        var classRates = studentsWithStatus.GroupBy(x => new { x.ClassId, x.ClassName })
            .Select(g => new LanguageRateVm
            {
                Name = g.Key.ClassName,
                Total = g.Count(),
                Met = g.Count(x => x.Status == EvaluationStatus.Met || x.Status == EvaluationStatus.Exempt),
                Pending = g.Count(x => x.Status == EvaluationStatus.PendingVerification)
            }).OrderBy(x => x.Name).ToList();
        return Json(new { facultyRates, majorRates, yearRates, classRates });
    }

    [AllowAnonymous]
    [HttpGet]
    public IActionResult Error() => View("Error");

    [HttpGet]
    [Authorize(Policy = "ManageLanguageStandards")]
    public async Task<IActionResult> Audit(int page = 1, CancellationToken cancellationToken = default)
    {
        var rows = await db.AuditLogs.AsNoTracking().OrderByDescending(x => x.Id)
            .Skip((Math.Max(1, page) - 1) * 50).Take(50).ToListAsync(cancellationToken);
        return Json(rows);
    }

    private IActionResult ValidationErrors() => BadRequest(new
    {
        message = "Dữ liệu chưa hợp lệ.",
        errors = ModelState.Where(x => x.Value?.Errors.Count > 0)
            .ToDictionary(x => x.Key, x => x.Value!.Errors.Select(error => error.ErrorMessage).ToArray())
    });

    private IQueryable<LatestStudentEvaluationVm> LatestEvaluations()
    {
        var batchPerStudent = db.ForeignLanguageEvaluations.AsNoTracking()
            .GroupBy(x => x.StudentId)
            .Select(g => new
            {
                StudentId = g.Key,
                BatchId = g.OrderByDescending(x => x.Id).Select(x => x.EvaluationBatchId).First()
            });
        var rows = from evaluation in db.ForeignLanguageEvaluations.AsNoTracking()
                   join batch in batchPerStudent
                       on new { evaluation.StudentId, BatchId = evaluation.EvaluationBatchId }
                       equals new { batch.StudentId, batch.BatchId }
                   select evaluation;
        return rows.GroupBy(x => x.StudentId).Select(g => new LatestStudentEvaluationVm
        {
            StudentId = g.Key,
            EvaluatedAt = g.OrderByDescending(x => x.Id).Select(x => x.EvaluatedAt).First(),
            Status = g.Any(x => x.Status == EvaluationStatus.PendingVerification) ? EvaluationStatus.PendingVerification
                : g.Any(x => x.Status == EvaluationStatus.NotMet) ? EvaluationStatus.NotMet
                : g.All(x => x.Status == EvaluationStatus.Exempt) ? EvaluationStatus.Exempt
                : EvaluationStatus.Met
        });
    }

    private async Task AddAuditAsync(string action, object entity, CancellationToken cancellationToken)
    {
        var type = entity.GetType();
        var id = type.GetProperty("Id")?.GetValue(entity)?.ToString();
        var audit = CreateAudit(action, type.Name, id == "0" ? null : id);
        audit.RelatedEntity = entity;
        await db.AuditLogs.AddAsync(audit, cancellationToken);
    }

    public sealed class LatestStudentEvaluationVm
    {
        public int StudentId { get; set; }
        public EvaluationStatus Status { get; set; }
        public DateTimeOffset EvaluatedAt { get; set; }
    }

    public sealed class LanguageRateVm
    {
        public string Name { get; set; } = "";
        public int Total { get; set; }
        public int Met { get; set; }
        public int Pending { get; set; }
        public decimal Rate => Total == 0 ? 0 : Math.Round((decimal)Met * 100 / Total, 2);
    }

    private AuditLog CreateAudit(string action, string entityName, string? key) => new()
    {
        Action = action,
        EntityName = entityName,
        EntityKey = key,
        UserId = userManager.GetUserId(User),
        OccurredAt = DateTimeOffset.UtcNow
    };
}
