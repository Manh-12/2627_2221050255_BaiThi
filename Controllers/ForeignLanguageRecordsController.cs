using System.Globalization;
using System.Security.Claims;
using ClosedXML.Excel;
using _2627_2221050255_BaiThi.Data;
using _2627_2221050255_BaiThi.Models;
using _2627_2221050255_BaiThi.Services;
using _2627_2221050255_BaiThi.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace _2627_2221050255_BaiThi.Controllers;

[Authorize]
public sealed class ForeignLanguageRecordsController(
    ApplicationDbContext db,
    IStudentScopeService studentScope,
    IForeignLanguageEvaluationService evaluationService,
    IEvidenceStorage evidenceStorage,
    UserManager<IdentityUser> userManager,
    ILogger<ForeignLanguageRecordsController> logger) : Controller
{
    [HttpGet]
    public async Task<IActionResult> Results(string? search, bool? passed, int page = 1, string sort = "date", CancellationToken cancellationToken = default)
    {
        var students = studentScope.ForUser(db.Students.AsNoTracking(), User);
        var query = from result in db.StudentForeignLanguageResults.AsNoTracking()
                    join student in students on result.StudentId equals student.Id
                    where !result.IsVoided
                    select new ForeignLanguageResultRowVm
                    {
                        Id = result.Id,
                        StudentNumber = student.StudentNumber,
                        StudentName = student.FullName,
                        ExamName = result.Exam.Name,
                        StandardCode = result.StandardDetail.Standard.Code,
                        CertificateType = result.StandardDetail.CertificateType,
                        TotalScore = result.TotalScore,
                        ListeningScore = result.ListeningScore,
                        SpeakingScore = result.SpeakingScore,
                        ReadingScore = result.ReadingScore,
                        WritingScore = result.WritingScore,
                        IsPassed = result.IsPassed,
                        RecordedAt = result.RecordedAt
                    };
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.StudentNumber.Contains(term) || x.StudentName.Contains(term)
                || x.ExamName.Contains(term) || x.StandardCode.Contains(term));
        }
        if (passed.HasValue) query = query.Where(x => x.IsPassed == passed);
        query = sort switch
        {
            "student" => query.OrderBy(x => x.StudentNumber).ThenByDescending(x => x.Id),
            "score" => query.OrderByDescending(x => x.TotalScore).ThenBy(x => x.StudentNumber),
            "result" => query.OrderBy(x => x.IsPassed).ThenBy(x => x.StudentNumber),
            _ => query.OrderByDescending(x => x.Id)
        };
        var total = await query.CountAsync(cancellationToken);
        var rows = await query.Skip((Math.Max(page, 1) - 1) * 20).Take(20).ToListAsync(cancellationToken);
        return Json(new { total, rows });
    }

    [HttpGet]
    [Authorize(Policy = "ManageLanguageRecords")]
    public async Task<IActionResult> Participants(int examId, string? search, int page = 1, CancellationToken cancellationToken = default)
    {
        var students = studentScope.ForUser(db.Students.AsNoTracking(), User);
        var query = from result in db.StudentForeignLanguageResults.AsNoTracking()
                    join student in students on result.StudentId equals student.Id
                    where result.ExamId == examId && !result.IsVoided
                    select new
                    {
                        student.Id,
                        student.StudentNumber,
                        student.FullName,
                        student.ProgramCode,
                        student.EnrollmentYear,
                        result.TotalScore,
                        result.IsPassed
                    };
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.StudentNumber.Contains(term) || x.FullName.Contains(term));
        }
        var total = await query.CountAsync(cancellationToken);
        var rows = await query.OrderBy(x => x.StudentNumber).Skip((Math.Max(1, page) - 1) * 20).Take(20).ToListAsync(cancellationToken);
        return Json(new { total, rows });
    }

    [HttpGet]
    [Authorize(Policy = "ManageLanguageRecords")]
    public async Task<IActionResult> ExportResults(string? search, bool? passed, CancellationToken cancellationToken)
    {
        var students = studentScope.ForUser(db.Students.AsNoTracking(), User);
        var query = from result in db.StudentForeignLanguageResults.AsNoTracking()
                    join student in students on result.StudentId equals student.Id
                    where !result.IsVoided
                    select new
                    {
                        result.Id,
                        result.TotalScore,
                        result.ListeningScore,
                        result.SpeakingScore,
                        result.ReadingScore,
                        result.WritingScore,
                        result.IsPassed,
                        result.RecordedAt,
                        StudentNumber = student.StudentNumber,
                        StudentName = student.FullName,
                        ExamName = result.Exam.Name,
                        StandardCode = result.StandardDetail.Standard.Code,
                        CertificateType = result.StandardDetail.CertificateType
                    };
        if (passed.HasValue) query = query.Where(x => x.IsPassed == passed);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.StudentNumber.Contains(term) || x.StudentName.Contains(term)
                || x.ExamName.Contains(term) || x.StandardCode.Contains(term));
        }
        var rows = await query.OrderBy(x => x.StudentNumber).ThenByDescending(x => x.Id).ToListAsync(cancellationToken);
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Ket qua thi");
        var headers = new[] { "Mã sinh viên", "Họ tên", "Đợt thi", "Chuẩn", "Loại bài thi", "Tổng điểm", "Nghe", "Nói", "Đọc", "Viết", "Đạt", "Thời điểm nhập" };
        for (var i = 0; i < headers.Length; i++) sheet.Cell(1, i + 1).Value = headers[i];
        for (var i = 0; i < rows.Count; i++)
        {
            var item = rows[i];
            sheet.Cell(i + 2, 1).Value = item.StudentNumber;
            sheet.Cell(i + 2, 2).Value = item.StudentName;
            sheet.Cell(i + 2, 3).Value = item.ExamName;
            sheet.Cell(i + 2, 4).Value = item.StandardCode;
            sheet.Cell(i + 2, 5).Value = item.CertificateType;
            sheet.Cell(i + 2, 6).Value = item.TotalScore;
            sheet.Cell(i + 2, 7).Value = item.ListeningScore;
            sheet.Cell(i + 2, 8).Value = item.SpeakingScore;
            sheet.Cell(i + 2, 9).Value = item.ReadingScore;
            sheet.Cell(i + 2, 10).Value = item.WritingScore;
            sheet.Cell(i + 2, 11).Value = item.IsPassed ? "Có" : "Không";
            sheet.Cell(i + 2, 12).Value = item.RecordedAt.UtcDateTime;
        }
        sheet.Columns().AdjustToContents();
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return File(stream.ToArray(), "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "ket-qua-thi-ngoai-ngu.xlsx");
    }

    [HttpGet]
    public async Task<IActionResult> EditData(string kind, int id, CancellationToken cancellationToken)
    {
        switch (kind.ToLowerInvariant())
        {
            case "result":
                if (!User.IsInRole("Admin") && !User.IsInRole("TrainingOffice") && !User.IsInRole("LanguageCenter")
                    && !User.IsInRole("Faculty") && !User.IsInRole("Lecturer"))
                    return Forbid();
                return await db.StudentForeignLanguageResults.AsNoTracking()
                    .Where(x => x.Id == id && !x.IsVoided)
                    .Where(x => studentScope.ForUser(db.Students.AsNoTracking(), User).Any(s => s.Id == x.StudentId))
                    .Select(x => new
                    {
                        x.Id, x.StudentId, x.ExamId, x.StandardDetailId, x.TotalScore,
                        x.ListeningScore, x.SpeakingScore, x.ReadingScore, x.WritingScore
                    }).FirstOrDefaultAsync(cancellationToken) is { } result ? Json(result) : NotFound();
            case "certificate":
                return await db.ForeignLanguageCertificates.AsNoTracking()
                    .Where(x => x.Id == id && !x.IsVoided)
                    .Where(x => studentScope.ForUser(db.Students.AsNoTracking(), User).Any(s => s.Id == x.StudentId))
                    .Select(x => new
                    {
                        x.Id, x.StudentId, x.StandardDetailId, x.CertificateNumber,
                        x.IssuingOrganization, x.IssuedOn, x.ExpiresOn
                    }).FirstOrDefaultAsync(cancellationToken) is { } certificate ? Json(certificate) : NotFound();
            case "exemption":
                return await db.ForeignLanguageExemptions.AsNoTracking()
                    .Where(x => x.Id == id && !x.IsVoided)
                    .Where(x => studentScope.ForUser(db.Students.AsNoTracking(), User).Any(s => s.Id == x.StudentId))
                    .Select(x => new { x.Id, x.StudentId, x.Reason, x.LegalBasis })
                    .FirstOrDefaultAsync(cancellationToken) is { } exemption ? Json(exemption) : NotFound();
            default:
                return BadRequest(new { message = "Loại dữ liệu không hợp lệ." });
        }
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageLanguageRecords")]
    public async Task<IActionResult> SaveResult(ResultEditVm model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationErrors();
        if (!await studentScope.ForUser(db.Students, User).AnyAsync(x => x.Id == model.StudentId, cancellationToken))
            return Forbid();
        var detail = await db.ForeignLanguageStandardDetails.Include(x => x.Standard)
            .SingleOrDefaultAsync(x => x.Id == model.StandardDetailId, cancellationToken);
        var student = await db.Students.SingleOrDefaultAsync(x => x.Id == model.StudentId, cancellationToken);
        var exam = await db.ForeignLanguageExams.SingleOrDefaultAsync(x => x.Id == model.ExamId, cancellationToken);
        if (detail is null || student is null || exam is null)
            return BadRequest(new { message = "Sinh viên, đợt thi hoặc điều kiện chuẩn không tồn tại." });
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        if (!detail.Standard.IsActive || detail.Standard.EffectiveFrom > today
            || detail.Standard.EffectiveTo < today
            || detail.Standard.ProgramCode != "*" && detail.Standard.ProgramCode != student.ProgramCode
            || detail.Standard.EnrollmentYearFrom > student.EnrollmentYear
            || detail.Standard.EnrollmentYearTo < student.EnrollmentYear)
            return BadRequest(new { message = "Điều kiện chuẩn không áp dụng cho sinh viên hoặc ngày hiện tại." });
        if (exam.Status == ExamStatus.Cancelled)
            return BadRequest(new { message = "Không thể nhập kết quả cho đợt thi đã hủy." });
        var scores = new[] { model.TotalScore, model.ListeningScore, model.SpeakingScore, model.ReadingScore, model.WritingScore };
        if (detail.MaximumScore.HasValue && scores.Any(score => score > detail.MaximumScore))
            return BadRequest(new { message = $"Điểm không được vượt quá mức tối đa {detail.MaximumScore} đã cấu hình." });
        if (!evaluationService.MeetsConfiguredThresholds(detail, model.TotalScore, model.ListeningScore,
                model.SpeakingScore, model.ReadingScore, model.WritingScore)
            && detail.MinimumTotalScore is null && detail.MinimumListeningScore is null
                && detail.MinimumSpeakingScore is null && detail.MinimumReadingScore is null && detail.MinimumWritingScore is null)
            return BadRequest(new { message = "Điều kiện chuẩn chưa cấu hình ngưỡng điểm; không thể xét kết quả." });

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        StudentForeignLanguageResult entity;
        if (model.Id.HasValue)
        {
            entity = await db.StudentForeignLanguageResults.SingleOrDefaultAsync(x => x.Id == model.Id, cancellationToken)
                ?? throw new KeyNotFoundException("Không tìm thấy kết quả.");
            if (!await studentScope.ForUser(db.Students, User).AnyAsync(x => x.Id == entity.StudentId, cancellationToken))
                return Forbid();
            if (entity.IsVoided) return Conflict(new { message = "Kết quả đã hủy không thể chỉnh sửa." });
            await AddAuditAsync("Update", entity, $"Old scores: total={entity.TotalScore}, listening={entity.ListeningScore}, speaking={entity.SpeakingScore}, reading={entity.ReadingScore}, writing={entity.WritingScore}", cancellationToken);
        }
        else
        {
            if (await db.StudentForeignLanguageResults.AnyAsync(x => x.StudentId == model.StudentId && x.ExamId == model.ExamId && !x.IsVoided, cancellationToken))
                return Conflict(new { message = "Sinh viên đã có kết quả trong đợt thi này." });
            entity = new StudentForeignLanguageResult
            {
                StudentId = model.StudentId,
                ExamId = model.ExamId,
                RecordedAt = DateTimeOffset.UtcNow,
                RecordedByUserId = userManager.GetUserId(User)
            };
            db.StudentForeignLanguageResults.Add(entity);
            await AddAuditAsync("Create", entity, "Language exam result", cancellationToken);
        }
        entity.StudentId = model.StudentId;
        entity.ExamId = model.ExamId;
        entity.StandardDetailId = model.StandardDetailId;
        entity.TotalScore = model.TotalScore;
        entity.ListeningScore = model.ListeningScore;
        entity.SpeakingScore = model.SpeakingScore;
        entity.ReadingScore = model.ReadingScore;
        entity.WritingScore = model.WritingScore;
        entity.IsPassed = evaluationService.MeetsConfiguredThresholds(detail, model.TotalScore, model.ListeningScore,
            model.SpeakingScore, model.ReadingScore, model.WritingScore);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await evaluationService.EvaluateStudentAsync(student.Id, userManager.GetUserId(User), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            logger.LogWarning(exception, "Could not save result for student {StudentId} and exam {ExamId}", model.StudentId, model.ExamId);
            return Conflict(new { message = "Kết quả bị trùng hoặc vi phạm ràng buộc dữ liệu." });
        }
        return Ok(new { message = "Đã lưu kết quả và cập nhật xét chuẩn.", passed = entity.IsPassed });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageLanguageRecords")]
    public async Task<IActionResult> VoidResult(VoidResultVm model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationErrors();
        var entity = await db.StudentForeignLanguageResults.SingleOrDefaultAsync(x => x.Id == model.Id, cancellationToken);
        if (entity is null) return NotFound();
        if (!await studentScope.ForUser(db.Students, User).AnyAsync(x => x.Id == entity.StudentId, cancellationToken))
            return Forbid();
        if (entity.IsVoided) return Conflict(new { message = "Kết quả đã được hủy trước đó." });
        entity.IsVoided = true;
        entity.IsPassed = false;
        entity.VoidReason = model.Reason.Trim();
        entity.VoidedByUserId = userManager.GetUserId(User);
        entity.VoidedAt = DateTimeOffset.UtcNow;
        await AddAuditAsync("Void", entity, model.Reason, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await evaluationService.EvaluateStudentAsync(entity.StudentId, userManager.GetUserId(User), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(new { message = "Đã hủy mềm kết quả; lịch sử được bảo toàn." });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageLanguageRecords")]
    [RequestSizeLimit(15 * 1024 * 1024)]
    public async Task<IActionResult> ImportResults(IFormFile? file, CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0) return BadRequest(new { message = "Chọn tệp Excel để nhập." });
        if (file.Length > 15 * 1024 * 1024 || !string.Equals(Path.GetExtension(file.FileName), ".xlsx", StringComparison.OrdinalIgnoreCase))
            return BadRequest(new { message = "Chỉ nhận tệp .xlsx không vượt quá 15 MB." });

        XLWorkbook workbook;
        try
        {
            workbook = new XLWorkbook(file.OpenReadStream());
        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or ArgumentException)
        {
            logger.LogWarning(exception, "Rejected malformed language results workbook");
            return BadRequest(new { message = "Tệp Excel không đọc được hoặc bị hỏng." });
        }
        using (workbook)
        {
        var sheet = workbook.Worksheets.FirstOrDefault();
        if (sheet is null) return BadRequest(new { message = "Tệp không có worksheet." });
        var headerCells = sheet.Row(1).CellsUsed().Select(x => new { Name = x.GetString().Trim(), Column = x.Address.ColumnNumber }).ToList();
        if (headerCells.GroupBy(x => x.Name, StringComparer.OrdinalIgnoreCase).Any(x => x.Count() > 1))
            return BadRequest(new { message = "Dòng tiêu đề có cột bị trùng." });
        var headers = headerCells.ToDictionary(x => x.Name, x => x.Column, StringComparer.OrdinalIgnoreCase);
        var requiredHeaders = new[] { "StudentNumber", "ExamId", "StandardDetailId", "TotalScore", "ListeningScore", "SpeakingScore", "ReadingScore", "WritingScore" };
        var missing = requiredHeaders.Where(x => !headers.ContainsKey(x)).ToList();
        if (missing.Count > 0) return BadRequest(new { message = $"Thiếu cột: {string.Join(", ", missing)}" });
        if (sheet.LastRowUsed()?.RowNumber() > 5001) return BadRequest(new { message = "Mỗi lần nhập tối đa 5.000 dòng." });

        var studentMap = await studentScope.ForUser(db.Students.AsNoTracking(), User)
            .ToDictionaryAsync(x => x.StudentNumber, StringComparer.OrdinalIgnoreCase, cancellationToken);
        var exams = await db.ForeignLanguageExams.AsNoTracking().ToDictionaryAsync(x => x.Id, cancellationToken);
        var details = await db.ForeignLanguageStandardDetails.AsNoTracking().Include(x => x.Standard)
            .ToDictionaryAsync(x => x.Id, cancellationToken);
        var pending = new List<StudentForeignLanguageResult>();
        var errors = new List<string>();
        var seen = new HashSet<(int StudentId, int ExamId)>();
        var lastRow = sheet.LastRowUsed()?.RowNumber() ?? 1;
        for (var rowNumber = 2; rowNumber <= lastRow; rowNumber++)
        {
            var row = sheet.Row(rowNumber);
            if (row.CellsUsed().All(cell => cell.IsEmpty())) continue;
            var studentNumber = row.Cell(headers["StudentNumber"]).GetString().Trim();
            if (!studentMap.TryGetValue(studentNumber, out var student)
                || !int.TryParse(row.Cell(headers["ExamId"]).GetString(), out var examId)
                || !int.TryParse(row.Cell(headers["StandardDetailId"]).GetString(), out var detailId)
                || !exams.TryGetValue(examId, out var exam)
                || !details.TryGetValue(detailId, out var detail))
            {
                errors.Add($"Dòng {rowNumber}: mã sinh viên, mã đợt thi hoặc mã điều kiện không hợp lệ.");
                continue;
            }
            var studentId = student.Id;
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            if (exam.Status == ExamStatus.Cancelled || !detail.Standard.IsActive
                || detail.Standard.EffectiveFrom > today || detail.Standard.EffectiveTo < today
                || detail.Standard.ProgramCode != "*" && detail.Standard.ProgramCode != student.ProgramCode
                || detail.Standard.EnrollmentYearFrom > student.EnrollmentYear
                || detail.Standard.EnrollmentYearTo < student.EnrollmentYear)
            {
                errors.Add($"Dòng {rowNumber}: đợt thi hoặc điều kiện chuẩn không áp dụng cho sinh viên.");
                continue;
            }
            if (!TryReadScore(row, headers["TotalScore"], out var total)
                || !TryReadScore(row, headers["ListeningScore"], out var listening)
                || !TryReadScore(row, headers["SpeakingScore"], out var speaking)
                || !TryReadScore(row, headers["ReadingScore"], out var reading)
                || !TryReadScore(row, headers["WritingScore"], out var writing))
            {
                errors.Add($"Dòng {rowNumber}: điểm phải là số từ 0 đến 100 hoặc để trống.");
                continue;
            }
            if (detail.MaximumScore.HasValue && new[] { total, listening, speaking, reading, writing }.Any(score => score > detail.MaximumScore))
            {
                errors.Add($"Dòng {rowNumber}: điểm vượt quá điểm tối đa đã cấu hình.");
                continue;
            }
            if (detail.MinimumTotalScore is null && detail.MinimumListeningScore is null
                && detail.MinimumSpeakingScore is null && detail.MinimumReadingScore is null && detail.MinimumWritingScore is null)
            {
                errors.Add($"Dòng {rowNumber}: điều kiện chuẩn chưa cấu hình ngưỡng điểm.");
                continue;
            }
            if (!seen.Add((studentId, examId)))
            {
                errors.Add($"Dòng {rowNumber}: sinh viên bị trùng đợt thi trong tệp.");
                continue;
            }
            pending.Add(new StudentForeignLanguageResult
            {
                StudentId = studentId, ExamId = examId, StandardDetailId = detailId,
                TotalScore = total, ListeningScore = listening, SpeakingScore = speaking, ReadingScore = reading, WritingScore = writing,
                IsPassed = evaluationService.MeetsConfiguredThresholds(detail, total, listening, speaking, reading, writing),
                RecordedAt = DateTimeOffset.UtcNow, RecordedByUserId = userManager.GetUserId(User)
            });
        }

        if (pending.Count > 0)
        {
            var studentIds = pending.Select(x => x.StudentId).Distinct().ToArray();
            var examIds = pending.Select(x => x.ExamId).Distinct().ToArray();
            var duplicates = await db.StudentForeignLanguageResults.Where(x => !x.IsVoided
                    && studentIds.Contains(x.StudentId) && examIds.Contains(x.ExamId))
                .Select(x => new { x.StudentId, x.ExamId }).ToListAsync(cancellationToken);
            foreach (var duplicate in duplicates)
            {
                errors.Add($"Đã tồn tại kết quả cho sinh viên ID {duplicate.StudentId}, đợt thi ID {duplicate.ExamId}.");
            }
        }
        if (errors.Count > 0)
            return BadRequest(new ImportResultVm { Errors = errors });
        if (pending.Count == 0) return BadRequest(new { message = "Không tìm thấy dòng dữ liệu để nhập." });

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.StudentForeignLanguageResults.AddRange(pending);
        foreach (var row in pending)
            await AddAuditAsync("Import", row, "Imported from validated Excel workbook.", cancellationToken);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            foreach (var studentId in pending.Select(x => x.StudentId).Distinct())
                await evaluationService.EvaluateStudentAsync(studentId, userManager.GetUserId(User), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            logger.LogWarning(exception, "Could not import validated language results");
            return Conflict(new { message = "Không thể nhập; dữ liệu trùng hoặc không thỏa ràng buộc." });
        }
        return Ok(new ImportResultVm { Imported = pending.Count });
        }
    }

    [HttpGet]
    public async Task<IActionResult> Certificates(string? search, ApprovalStatus? status, int page = 1, string sort = "date", CancellationToken cancellationToken = default)
    {
        var students = studentScope.ForUser(db.Students.AsNoTracking(), User);
        var query = from certificate in db.ForeignLanguageCertificates.AsNoTracking()
                    join student in students on certificate.StudentId equals student.Id
                    where !certificate.IsVoided
                    select new EvidenceRowVm
                    {
                        Id = certificate.Id,
                        StudentId = certificate.StudentId,
                        StudentNumber = student.StudentNumber,
                        StudentName = student.FullName,
                        Type = certificate.CertificateNumber,
                        EvidenceName = certificate.EvidencePath,
                        CreatedAt = certificate.SubmittedAt,
                        Status = certificate.Status,
                        ReviewNote = certificate.ReviewNote
                    };
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.StudentNumber.Contains(term) || x.StudentName.Contains(term) || x.Type.Contains(term));
        }
        if (status.HasValue) query = query.Where(x => x.Status == status);
        var total = await query.CountAsync(cancellationToken);
        query = sort == "name" ? query.OrderBy(x => x.StudentName).ThenBy(x => x.StudentNumber)
            : sort == "status" ? query.OrderBy(x => x.Status).ThenBy(x => x.StudentNumber)
            : query.OrderByDescending(x => x.Id);
        var rows = await query.Skip((Math.Max(page, 1) - 1) * 20).Take(20).ToListAsync(cancellationToken);
        return Json(new { total, rows });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(12 * 1024 * 1024)]
    public async Task<IActionResult> SaveCertificate(CertificateEditVm model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationErrors();
        if (!await studentScope.ForUser(db.Students, User).AnyAsync(x => x.Id == model.StudentId, cancellationToken))
            return Forbid();
        var detail = await db.ForeignLanguageStandardDetails.FindAsync([model.StandardDetailId], cancellationToken);
        if (detail is null) return BadRequest(new { message = "Điều kiện chuẩn không tồn tại." });

        ForeignLanguageCertificate entity;
        if (model.Id.HasValue)
        {
            entity = await db.ForeignLanguageCertificates.SingleOrDefaultAsync(x => x.Id == model.Id && !x.IsVoided, cancellationToken)
                ?? throw new KeyNotFoundException("Không tìm thấy chứng chỉ.");
            if (!await studentScope.ForUser(db.Students, User).AnyAsync(x => x.Id == entity.StudentId, cancellationToken))
                return Forbid();
            if (entity.Status != ApprovalStatus.Pending && !User.IsInRole("Admin"))
                return Conflict(new { message = "Chỉ chứng chỉ đang chờ duyệt mới được chỉnh sửa." });
        }
        else
        {
            entity = new ForeignLanguageCertificate { StudentId = model.StudentId };
            db.ForeignLanguageCertificates.Add(entity);
        }

        if (model.Evidence is not null)
        {
            try { entity.EvidencePath = await evidenceStorage.SaveAsync(model.Evidence, cancellationToken); }
            catch (InvalidDataException exception) { return BadRequest(new { message = exception.Message }); }
        }
        else if (!model.Id.HasValue)
        {
            return BadRequest(new { message = "Cần tải lên tệp minh chứng." });
        }
        entity.StudentId = model.StudentId;
        entity.StandardDetailId = model.StandardDetailId;
        entity.CertificateNumber = model.CertificateNumber.Trim();
        entity.IssuingOrganization = model.IssuingOrganization.Trim();
        entity.IssuedOn = model.IssuedOn;
        entity.ExpiresOn = model.ExpiresOn;
        entity.Status = ApprovalStatus.Pending;
        entity.SubmittedAt = DateTimeOffset.UtcNow;
        entity.IsVerified = false;
        entity.ReviewedByUserId = null;
        entity.ReviewedAt = null;
        entity.ReviewNote = null;
        await AddAuditAsync(model.Id.HasValue ? "Update" : "Create", entity, "Certificate submitted; verification reset to pending.", cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await evaluationService.EvaluateStudentAsync(entity.StudentId, userManager.GetUserId(User), cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateException exception)
        {
            await transaction.RollbackAsync(cancellationToken);
            logger.LogWarning(exception, "Could not save certificate {CertificateNumber}", model.CertificateNumber);
            return Conflict(new { message = "Số hiệu chứng chỉ đã tồn tại hoặc dữ liệu không hợp lệ." });
        }
        return Ok(new { message = "Đã lưu chứng chỉ và chuyển sang chờ xác minh.", id = entity.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageLanguageStandards")]
    public async Task<IActionResult> ReviewCertificate(ReviewVm model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationErrors();
        var entity = await db.ForeignLanguageCertificates.SingleOrDefaultAsync(x => x.Id == model.Id && !x.IsVoided, cancellationToken);
        if (entity is null) return NotFound();
        if (entity.Status != ApprovalStatus.Pending) return Conflict(new { message = "Chỉ hồ sơ chờ xác minh mới được duyệt." });
        if (model.Approve && entity.ExpiresOn < DateOnly.FromDateTime(DateTime.UtcNow))
            return BadRequest(new { message = "Không thể xác minh chứng chỉ đã hết hạn." });
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        entity.Status = model.Approve ? ApprovalStatus.Approved : ApprovalStatus.Rejected;
        entity.IsVerified = model.Approve;
        entity.ReviewedByUserId = userManager.GetUserId(User);
        entity.ReviewedAt = DateTimeOffset.UtcNow;
        entity.ReviewNote = model.Note?.Trim();
        await AddAuditAsync(model.Approve ? "Approve" : "Reject", entity, entity.ReviewNote, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await evaluationService.EvaluateStudentAsync(entity.StudentId, userManager.GetUserId(User), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(new { message = model.Approve ? "Đã xác minh chứng chỉ." : "Đã từ chối chứng chỉ." });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageLanguageStandards")]
    public async Task<IActionResult> DeleteCertificate(int id, string reason, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
            return BadRequest(new { message = "Cần ghi lý do hủy (tối đa 500 ký tự)." });
        var entity = await db.ForeignLanguageCertificates.SingleOrDefaultAsync(x => x.Id == id && !x.IsVoided, cancellationToken);
        if (entity is null) return NotFound();
        entity.IsVoided = true;
        entity.Status = ApprovalStatus.Rejected;
        entity.IsVerified = false;
        entity.ReviewNote = reason.Trim();
        entity.ReviewedAt = DateTimeOffset.UtcNow;
        entity.ReviewedByUserId = userManager.GetUserId(User);
        await AddAuditAsync("Void", entity, reason.Trim(), cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await evaluationService.EvaluateStudentAsync(entity.StudentId, userManager.GetUserId(User), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(new { message = "Đã hủy chứng chỉ; tệp và dấu vết kiểm toán được giữ lại." });
    }

    [HttpGet]
    public async Task<IActionResult> Exemptions(string? search, ApprovalStatus? status, int page = 1, string sort = "date", CancellationToken cancellationToken = default)
    {
        var students = studentScope.ForUser(db.Students.AsNoTracking(), User);
        var query = from exemption in db.ForeignLanguageExemptions.AsNoTracking()
                    join student in students on exemption.StudentId equals student.Id
                    where !exemption.IsVoided
                    select new EvidenceRowVm
                    {
                        Id = exemption.Id,
                        StudentId = exemption.StudentId,
                        StudentNumber = student.StudentNumber,
                        StudentName = student.FullName,
                        Type = exemption.LegalBasis,
                        EvidenceName = exemption.EvidencePath,
                        CreatedAt = exemption.SubmittedAt,
                        Status = exemption.Status,
                        ReviewNote = exemption.DecisionNote
                    };
        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.StudentNumber.Contains(term) || x.StudentName.Contains(term) || x.Type.Contains(term));
        }
        if (status.HasValue) query = query.Where(x => x.Status == status);
        var total = await query.CountAsync(cancellationToken);
        query = sort == "name" ? query.OrderBy(x => x.StudentName).ThenBy(x => x.StudentNumber)
            : sort == "status" ? query.OrderBy(x => x.Status).ThenBy(x => x.StudentNumber)
            : query.OrderByDescending(x => x.Id);
        var rows = await query.Skip((Math.Max(page, 1) - 1) * 20).Take(20).ToListAsync(cancellationToken);
        return Json(new { total, rows });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [RequestSizeLimit(12 * 1024 * 1024)]
    public async Task<IActionResult> SaveExemption(EvidenceRecordEditVm model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationErrors();
        if (!await studentScope.ForUser(db.Students, User).AnyAsync(x => x.Id == model.StudentId, cancellationToken))
            return Forbid();
        ForeignLanguageExemption entity;
        if (model.Id.HasValue)
        {
            entity = await db.ForeignLanguageExemptions.SingleOrDefaultAsync(x => x.Id == model.Id && !x.IsVoided, cancellationToken)
                ?? throw new KeyNotFoundException("Không tìm thấy đề nghị miễn.");
            if (!await studentScope.ForUser(db.Students, User).AnyAsync(x => x.Id == entity.StudentId, cancellationToken))
                return Forbid();
            if (entity.Status != ApprovalStatus.Pending && !User.IsInRole("Admin"))
                return Conflict(new { message = "Chỉ đề nghị đang chờ duyệt mới được chỉnh sửa." });
        }
        else
        {
            entity = new ForeignLanguageExemption { StudentId = model.StudentId };
            db.ForeignLanguageExemptions.Add(entity);
        }
        if (model.Evidence is not null)
        {
            try { entity.EvidencePath = await evidenceStorage.SaveAsync(model.Evidence, cancellationToken); }
            catch (InvalidDataException exception) { return BadRequest(new { message = exception.Message }); }
        }
        else if (!model.Id.HasValue)
        {
            return BadRequest(new { message = "Cần tải lên tệp minh chứng." });
        }
        entity.StudentId = model.StudentId;
        entity.Reason = model.Reason.Trim();
        entity.LegalBasis = model.LegalBasis.Trim();
        entity.Status = ApprovalStatus.Pending;
        entity.SubmittedAt = DateTimeOffset.UtcNow;
        entity.ApprovedByUserId = null;
        entity.ApprovedAt = null;
        entity.DecisionNote = null;
        await AddAuditAsync(model.Id.HasValue ? "Update" : "Create", entity, "Exemption request submitted; approval reset to pending.", cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await evaluationService.EvaluateStudentAsync(entity.StudentId, userManager.GetUserId(User), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(new { message = "Đã lưu đề nghị miễn chuẩn; hồ sơ đang chờ phê duyệt.", id = entity.Id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageLanguageStandards")]
    public async Task<IActionResult> ReviewExemption(ReviewVm model, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid) return ValidationErrors();
        var entity = await db.ForeignLanguageExemptions.SingleOrDefaultAsync(x => x.Id == model.Id && !x.IsVoided, cancellationToken);
        if (entity is null) return NotFound();
        if (entity.Status != ApprovalStatus.Pending) return Conflict(new { message = "Chỉ đề nghị chờ duyệt mới được xử lý." });
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        entity.Status = model.Approve ? ApprovalStatus.Approved : ApprovalStatus.Rejected;
        entity.ApprovedByUserId = userManager.GetUserId(User);
        entity.ApprovedAt = DateTimeOffset.UtcNow;
        entity.DecisionNote = model.Note?.Trim();
        await AddAuditAsync(model.Approve ? "Approve" : "Reject", entity, entity.DecisionNote, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await evaluationService.EvaluateStudentAsync(entity.StudentId, userManager.GetUserId(User), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(new { message = model.Approve ? "Đã duyệt miễn chuẩn." : "Đã từ chối đề nghị miễn." });
    }

    [HttpPost, ValidateAntiForgeryToken]
    [Authorize(Policy = "ManageLanguageStandards")]
    public async Task<IActionResult> DeleteExemption(int id, string reason, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(reason) || reason.Length > 500)
            return BadRequest(new { message = "Cần ghi lý do hủy (tối đa 500 ký tự)." });
        var entity = await db.ForeignLanguageExemptions.SingleOrDefaultAsync(x => x.Id == id && !x.IsVoided, cancellationToken);
        if (entity is null) return NotFound();
        entity.IsVoided = true;
        entity.Status = ApprovalStatus.Rejected;
        entity.DecisionNote = reason.Trim();
        entity.ApprovedByUserId = userManager.GetUserId(User);
        entity.ApprovedAt = DateTimeOffset.UtcNow;
        await AddAuditAsync("Void", entity, reason.Trim(), cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        await evaluationService.EvaluateStudentAsync(entity.StudentId, userManager.GetUserId(User), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Ok(new { message = "Đã hủy đề nghị miễn; lịch sử được bảo toàn." });
    }

    [HttpGet]
    public async Task<IActionResult> Evidence(string kind, int id, CancellationToken cancellationToken)
    {
        string fileName;
        int studentId;
        if (string.Equals(kind, "certificate", StringComparison.OrdinalIgnoreCase))
        {
            var row = await db.ForeignLanguageCertificates.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && !x.IsVoided, cancellationToken);
            if (row is null) return NotFound();
            fileName = row.EvidencePath;
            studentId = row.StudentId;
        }
        else if (string.Equals(kind, "exemption", StringComparison.OrdinalIgnoreCase))
        {
            var row = await db.ForeignLanguageExemptions.AsNoTracking().SingleOrDefaultAsync(x => x.Id == id && !x.IsVoided, cancellationToken);
            if (row is null) return NotFound();
            fileName = row.EvidencePath;
            studentId = row.StudentId;
        }
        else return BadRequest(new { message = "Loại minh chứng không hợp lệ." });

        if (!await studentScope.ForUser(db.Students.AsNoTracking(), User).AnyAsync(x => x.Id == studentId, cancellationToken))
            return Forbid();
        try
        {
            var stream = evidenceStorage.OpenRead(fileName);
            var contentType = Path.GetExtension(fileName).ToLowerInvariant() switch
            {
                ".pdf" => "application/pdf",
                ".png" => "image/png",
                _ => "image/jpeg"
            };
            return File(stream, contentType, enableRangeProcessing: false);
        }
        catch (FileNotFoundException)
        {
            return NotFound(new { message = "Không tìm thấy tệp minh chứng trên máy chủ." });
        }
    }

    private IActionResult ValidationErrors() => BadRequest(new
    {
        message = "Dữ liệu chưa hợp lệ.",
        errors = ModelState.Where(x => x.Value?.Errors.Count > 0)
            .ToDictionary(x => x.Key, x => x.Value!.Errors.Select(error => error.ErrorMessage).ToArray())
    });

    private async Task AddAuditAsync(string action, object entity, string? details, CancellationToken cancellationToken)
    {
        var type = entity.GetType();
        var key = type.GetProperty("Id")?.GetValue(entity)?.ToString();
        await db.AuditLogs.AddAsync(new AuditLog
        {
            Action = action,
            EntityName = type.Name,
            EntityKey = key,
            UserId = userManager.GetUserId(User),
            OccurredAt = DateTimeOffset.UtcNow,
            Details = details,
            RelatedEntity = entity
        }, cancellationToken);
    }

    private bool TryReadScore(IXLRow row, int column, out decimal? score)
    {
        var value = row.Cell(column).GetString().Trim();
        if (string.IsNullOrEmpty(value))
        {
            score = null;
            return true;
        }
        if (decimal.TryParse(value, NumberStyles.Number, CultureInfo.InvariantCulture, out var parsed) && parsed is >= 0 and <= 100)
        {
            score = parsed;
            return true;
        }
        score = null;
        return false;
    }
}
