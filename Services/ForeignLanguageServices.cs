using System.Security.Claims;
using _2627_2221050255_BaiThi.Data;
using _2627_2221050255_BaiThi.Models;
using Microsoft.EntityFrameworkCore;

namespace _2627_2221050255_BaiThi.Services;

public interface IForeignLanguageEvaluationService
{
    Task<IReadOnlyList<ForeignLanguageEvaluation>> EvaluateStudentAsync(int studentId, string? userId, CancellationToken cancellationToken);
    bool MeetsConfiguredThresholds(ForeignLanguageStandardDetail detail, decimal? total, decimal? listening, decimal? speaking, decimal? reading, decimal? writing);
}

public sealed class ForeignLanguageEvaluationService(ApplicationDbContext db) : IForeignLanguageEvaluationService
{
    public async Task<IReadOnlyList<ForeignLanguageEvaluation>> EvaluateStudentAsync(int studentId, string? userId, CancellationToken cancellationToken)
    {
        var student = await db.Students.SingleOrDefaultAsync(x => x.Id == studentId, cancellationToken)
            ?? throw new KeyNotFoundException("Không tìm thấy sinh viên.");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var standards = await db.ForeignLanguageStandards
            .Include(x => x.Details)
            .Where(x => x.IsActive
                && x.EffectiveFrom <= today
                && (x.EffectiveTo == null || x.EffectiveTo >= today)
                && (x.EnrollmentYearFrom == null || x.EnrollmentYearFrom <= student.EnrollmentYear)
                && (x.EnrollmentYearTo == null || x.EnrollmentYearTo >= student.EnrollmentYear)
                && (x.ProgramCode == "*" || x.ProgramCode == student.ProgramCode))
            .OrderByDescending(x => x.ProgramCode == student.ProgramCode)
            .ThenByDescending(x => x.EffectiveFrom)
            .ThenByDescending(x => x.Version)
            .ToListAsync(cancellationToken);

        if (standards.Count == 0)
        {
            return Array.Empty<ForeignLanguageEvaluation>();
        }

        var details = standards.SelectMany(x => x.Details).ToList();
        var detailIds = details.Select(x => x.Id).ToArray();
        var verifiedDetailIds = await db.ForeignLanguageCertificates
            .Where(x =>
            x.StudentId == studentId && !x.IsVoided && x.IsVerified && x.Status == ApprovalStatus.Approved
            && (x.ExpiresOn == null || x.ExpiresOn >= today)
            && detailIds.Contains(x.StandardDetailId))
            .Select(x => x.StandardDetailId)
            .Distinct()
            .ToListAsync(cancellationToken);
        var pendingDetailIds = await db.ForeignLanguageCertificates
            .Where(x => x.StudentId == studentId && !x.IsVoided && x.Status == ApprovalStatus.Pending
                && x.IssuedOn <= today && (x.ExpiresOn == null || x.ExpiresOn >= today)
                && detailIds.Contains(x.StandardDetailId))
            .Select(x => x.StandardDetailId)
            .Distinct()
            .ToListAsync(cancellationToken);
        var hasPendingExemption = await db.ForeignLanguageExemptions.AnyAsync(x =>
            x.StudentId == studentId && !x.IsVoided && x.Status == ApprovalStatus.Pending, cancellationToken);
        var approvedExemption = await db.ForeignLanguageExemptions.AnyAsync(x =>
            x.StudentId == studentId && !x.IsVoided && x.Status == ApprovalStatus.Approved, cancellationToken);
        var results = await db.StudentForeignLanguageResults
            .Where(x => x.StudentId == studentId && !x.IsVoided && detailIds.Contains(x.StandardDetailId))
            .ToListAsync(cancellationToken);

        var evaluations = new List<ForeignLanguageEvaluation>();
        var evaluatedAt = DateTimeOffset.UtcNow;
        var batchId = Guid.NewGuid();
        foreach (var standard in standards)
        {
            var standardDetailIds = standard.Details.Select(detail => detail.Id).ToHashSet();
            var status = approvedExemption ? EvaluationStatus.Exempt
                : standardDetailIds.Overlaps(verifiedDetailIds)
                    || standard.Details.Any(detail => results.Any(result => result.StandardDetailId == detail.Id && result.IsPassed))
                    ? EvaluationStatus.Met
                    : hasPendingExemption || standardDetailIds.Overlaps(pendingDetailIds)
                        ? EvaluationStatus.PendingVerification
                        : EvaluationStatus.NotMet;

            var explanation = status switch
            {
                EvaluationStatus.Exempt => "Sinh viên có quyết định miễn chuẩn đã được phê duyệt.",
                EvaluationStatus.Met => "Đã đáp ứng ít nhất một điều kiện thi hoặc chứng chỉ hợp lệ trong chuẩn.",
                EvaluationStatus.PendingVerification => "Có chứng từ hoặc đề nghị miễn đang chờ xác minh.",
                _ => "Chưa có kết quả đạt hoặc chứng chỉ hợp lệ theo chuẩn đang áp dụng."
            };
            evaluations.Add(new ForeignLanguageEvaluation
            {
                StudentId = studentId,
                StandardId = standard.Id,
                EvaluationBatchId = batchId,
                Status = status,
                Explanation = explanation,
                EvaluatedAt = evaluatedAt,
                EvaluatedByUserId = userId
            });
        }

        db.ForeignLanguageEvaluations.AddRange(evaluations);
        await db.AuditLogs.AddAsync(new AuditLog
        {
            Action = "Evaluate",
            EntityName = nameof(ForeignLanguageEvaluation),
            EntityKey = studentId.ToString(),
            UserId = userId,
            Details = $"Created {evaluations.Count} evaluation snapshot(s)."
        }, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        return evaluations;
    }

    public bool MeetsConfiguredThresholds(ForeignLanguageStandardDetail detail, decimal? total, decimal? listening, decimal? speaking, decimal? reading, decimal? writing)
    {
        if (detail.MinimumTotalScore is null && detail.MinimumListeningScore is null
            && detail.MinimumSpeakingScore is null && detail.MinimumReadingScore is null
            && detail.MinimumWritingScore is null)
        {
            return false;
        }

        return Meets(total, detail.MinimumTotalScore)
            && Meets(listening, detail.MinimumListeningScore)
            && Meets(speaking, detail.MinimumSpeakingScore)
            && Meets(reading, detail.MinimumReadingScore)
            && Meets(writing, detail.MinimumWritingScore);
    }

    private static bool Meets(decimal? score, decimal? minimum) => minimum is null || score >= minimum;
}

public interface IStudentScopeService
{
    IQueryable<Student> ForUser(IQueryable<Student> students, ClaimsPrincipal user);
}

public sealed class StudentScopeService : IStudentScopeService
{
    public IQueryable<Student> ForUser(IQueryable<Student> students, ClaimsPrincipal user)
    {
        if (user.IsInRole("Admin") || user.IsInRole("TrainingOffice") || user.IsInRole("LanguageCenter"))
        {
            return students;
        }

        if (user.IsInRole("Student"))
        {
            var userId = user.FindFirstValue(ClaimTypes.NameIdentifier);
            return userId is null ? students.Where(_ => false) : students.Where(x => x.IdentityUserId == userId);
        }

        if (user.IsInRole("Faculty") || user.IsInRole("Lecturer"))
        {
            return int.TryParse(user.FindFirstValue("facultyId"), out var facultyId)
                ? students.Where(x => x.FacultyId == facultyId)
                : students.Where(_ => false);
        }

        return students.Where(_ => false);
    }
}

public interface IEvidenceStorage
{
    Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken);
    FileStream OpenRead(string evidenceName);
}

public sealed class EvidenceStorage(IWebHostEnvironment environment) : IEvidenceStorage
{
    private const long MaximumBytes = 10 * 1024 * 1024;
    private static readonly IReadOnlyDictionary<string, byte[]> Signatures = new Dictionary<string, byte[]>
    {
        [".pdf"] = "%PDF-"u8.ToArray(),
        [".png"] = [0x89, 0x50, 0x4e, 0x47, 0x0d, 0x0a, 0x1a, 0x0a],
        [".jpg"] = [0xff, 0xd8, 0xff],
        [".jpeg"] = [0xff, 0xd8, 0xff]
    };

    public async Task<string> SaveAsync(IFormFile file, CancellationToken cancellationToken)
    {
        if (file.Length is <= 0 or > MaximumBytes)
        {
            throw new InvalidDataException("Tệp minh chứng phải lớn hơn 0 và không vượt quá 10 MB.");
        }

        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (!Signatures.TryGetValue(extension, out var signature))
        {
            throw new InvalidDataException("Chỉ chấp nhận PDF, JPG hoặc PNG.");
        }

        await using var input = file.OpenReadStream();
        var header = new byte[signature.Length];
        var count = await input.ReadAsync(header, cancellationToken);
        if (count != signature.Length || !header.AsSpan().SequenceEqual(signature))
        {
            throw new InvalidDataException("Nội dung tệp không khớp với định dạng được phép.");
        }

        var folder = Path.Combine(environment.ContentRootPath, "App_Data", "evidence");
        Directory.CreateDirectory(folder);
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var path = Path.Combine(folder, fileName);
        input.Position = 0;
        await using var output = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        await input.CopyToAsync(output, cancellationToken);
        return fileName;
    }

    public FileStream OpenRead(string evidenceName)
    {
        var fileName = Path.GetFileName(evidenceName);
        if (!string.Equals(fileName, evidenceName, StringComparison.Ordinal)
            || !Signatures.ContainsKey(Path.GetExtension(fileName).ToLowerInvariant()))
            throw new FileNotFoundException("Tệp minh chứng không hợp lệ.");
        var folder = Path.Combine(environment.ContentRootPath, "App_Data", "evidence");
        return new FileStream(Path.Combine(folder, fileName), FileMode.Open, FileAccess.Read, FileShare.Read);
    }
}
