using System.ComponentModel.DataAnnotations;
using _2627_2221050255_BaiThi.Models;
using Microsoft.AspNetCore.Http;

namespace _2627_2221050255_BaiThi.ViewModels;

public sealed class ForeignLanguageIndexVm
{
    public string? Search { get; set; }
    public int? FacultyId { get; set; }
    public int? ClassId { get; set; }
    public int? EnrollmentYear { get; set; }
    public EvaluationStatus? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
    public int TotalRows { get; set; }
    public int TotalStudents { get; set; }
    public int MetCount { get; set; }
    public int NotMetCount { get; set; }
    public int PendingCount { get; set; }
    public List<StudentEvaluationRowVm> Rows { get; set; } = [];
    public List<Faculty> Faculties { get; set; } = [];
    public List<StudentClass> Classes { get; set; } = [];
}

public sealed class StudentEvaluationRowVm
{
    public int StudentId { get; set; }
    public int FacultyId { get; set; }
    public int? ClassId { get; set; }
    public string StudentNumber { get; set; } = "";
    public string FullName { get; set; } = "";
    public string Faculty { get; set; } = "";
    public string? ClassName { get; set; }
    public string? MajorName { get; set; }
    public int EnrollmentYear { get; set; }
    public string ProgramCode { get; set; } = "";
    public EvaluationStatus? Status { get; set; }
    public DateTimeOffset? EvaluatedAt { get; set; }
}

public sealed class StandardEditVm : IValidatableObject
{
    public int? Id { get; set; }
    [Required, StringLength(40)] public string Code { get; set; } = "";
    [Required, StringLength(200)] public string Name { get; set; } = "";
    [Required, StringLength(80)] public string LanguageType { get; set; } = "";
    [Required, StringLength(80)] public string RequiredLevel { get; set; } = "";
    [Range(1900, 2200)] public int? EnrollmentYearFrom { get; set; }
    [Range(1900, 2200)] public int? EnrollmentYearTo { get; set; }
    [Required, StringLength(50)] public string ProgramCode { get; set; } = "*";
    [Range(1, int.MaxValue)] public int Version { get; set; } = 1;
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    [StringLength(300)] public string? ReferenceDocument { get; set; }
    public bool IsActive { get; set; } = true;

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EffectiveFrom == default)
            yield return new ValidationResult("Cần nhập ngày bắt đầu hiệu lực.", [nameof(EffectiveFrom)]);
        if (EffectiveTo < EffectiveFrom)
            yield return new ValidationResult("Ngày kết thúc hiệu lực phải bằng hoặc sau ngày bắt đầu.", [nameof(EffectiveTo)]);
        if (EnrollmentYearFrom.HasValue && EnrollmentYearTo.HasValue && EnrollmentYearTo < EnrollmentYearFrom)
            yield return new ValidationResult("Khóa kết thúc phải bằng hoặc sau khóa bắt đầu.", [nameof(EnrollmentYearTo)]);
    }
}

public sealed class StandardDetailEditVm : IValidatableObject
{
    public int? Id { get; set; }
    [Required] public int StandardId { get; set; }
    [Required, StringLength(80)] public string CertificateType { get; set; } = "";
    [Required, StringLength(80)] public string TestFormat { get; set; } = "";
    [Required, StringLength(80)] public string EquivalentLevel { get; set; } = "";
    [Range(0, 100)] public decimal? MinimumTotalScore { get; set; }
    [Range(0, 100)] public decimal? MinimumListeningScore { get; set; }
    [Range(0, 100)] public decimal? MinimumSpeakingScore { get; set; }
    [Range(0, 100)] public decimal? MinimumReadingScore { get; set; }
    [Range(0, 100)] public decimal? MinimumWritingScore { get; set; }
    [Range(0, 100)] public decimal? MaximumScore { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (MinimumTotalScore is null && MinimumListeningScore is null && MinimumSpeakingScore is null
            && MinimumReadingScore is null && MinimumWritingScore is null)
            yield return new ValidationResult("Phải cấu hình ít nhất một ngưỡng điểm.", [nameof(MinimumTotalScore)]);
        foreach (var (name, value) in new[]
        {
            (nameof(MinimumTotalScore), MinimumTotalScore), (nameof(MinimumListeningScore), MinimumListeningScore),
            (nameof(MinimumSpeakingScore), MinimumSpeakingScore), (nameof(MinimumReadingScore), MinimumReadingScore),
            (nameof(MinimumWritingScore), MinimumWritingScore)
        })
            if (MaximumScore.HasValue && value > MaximumScore)
                yield return new ValidationResult("Ngưỡng điểm không được vượt quá điểm tối đa.", [name]);
    }
}

public sealed class StudentEditVm
{
    public int? Id { get; set; }
    [Required, StringLength(30)] public string StudentNumber { get; set; } = "";
    [Required, StringLength(150)] public string FullName { get; set; } = "";
    [Range(1900, 2200)] public int EnrollmentYear { get; set; }
    [Required, StringLength(50)] public string ProgramCode { get; set; } = "";
    [Required] public int FacultyId { get; set; }
    public int? ClassId { get; set; }
    [StringLength(450)] public string? IdentityUserId { get; set; }
}

public sealed class FacultyEditVm
{
    public int? Id { get; set; }
    [Required, StringLength(20)] public string Code { get; set; } = "";
    [Required, StringLength(150)] public string Name { get; set; } = "";
    [StringLength(1000)] public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class ClassEditVm
{
    public int? Id { get; set; }
    [Required, StringLength(30)] public string Code { get; set; } = "";
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [Range(1, int.MaxValue)] public int FacultyId { get; set; }
}

public sealed class ExamEditVm
{
    public int? Id { get; set; }
    [Required, StringLength(160)] public string Name { get; set; } = "";
    public DateOnly ExamDate { get; set; }
    [Required, StringLength(80)] public string Format { get; set; } = "";
    public ExamStatus Status { get; set; }
    [StringLength(300)] public string? Location { get; set; }
}

public sealed class ResultEditVm
{
    public int? Id { get; set; }
    [Required] public int StudentId { get; set; }
    [Required] public int ExamId { get; set; }
    [Required] public int StandardDetailId { get; set; }
    [Range(0, 100)] public decimal? TotalScore { get; set; }
    [Range(0, 100)] public decimal? ListeningScore { get; set; }
    [Range(0, 100)] public decimal? SpeakingScore { get; set; }
    [Range(0, 100)] public decimal? ReadingScore { get; set; }
    [Range(0, 100)] public decimal? WritingScore { get; set; }
}

public sealed class CertificateEditVm : IValidatableObject
{
    public int? Id { get; set; }
    [Required] public int StudentId { get; set; }
    [Required] public int StandardDetailId { get; set; }
    [Required, StringLength(100)] public string CertificateNumber { get; set; } = "";
    [Required, StringLength(150)] public string IssuingOrganization { get; set; } = "";
    public DateOnly IssuedOn { get; set; }
    public DateOnly? ExpiresOn { get; set; }
    public IFormFile? Evidence { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ExpiresOn < IssuedOn)
            yield return new ValidationResult("Ngày hết hạn phải bằng hoặc sau ngày cấp.", [nameof(ExpiresOn)]);
        if (IssuedOn > DateOnly.FromDateTime(DateTime.UtcNow))
            yield return new ValidationResult("Ngày cấp không thể nằm trong tương lai.", [nameof(IssuedOn)]);
        if (!Id.HasValue && Evidence is null)
            yield return new ValidationResult("Cần tải lên tệp minh chứng.", [nameof(Evidence)]);
    }
}

public sealed class ExemptionEditVm
{
    public int? Id { get; set; }
    [Required] public int StudentId { get; set; }
    [Required, StringLength(1000)] public string Reason { get; set; } = "";
    [Required, StringLength(500)] public string LegalBasis { get; set; } = "";
    public IFormFile? Evidence { get; set; }
}

public sealed class ReviewVm
{
    public int Id { get; set; }
    public bool Approve { get; set; }
    [StringLength(500)] public string? Note { get; set; }
}

public sealed class ImportResultVm
{
    public int Imported { get; set; }
    public List<string> Errors { get; set; } = [];
}
