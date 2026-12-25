using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace _2627_2221050255_BaiThi.Models;

public enum ExamStatus { Planned, Open, Completed, Cancelled }
public enum ApprovalStatus { Pending, Approved, Rejected }
public enum EvaluationStatus { NotMet, Met, PendingVerification, Exempt }

public sealed class Faculty
{
    public int Id { get; set; }
    [Required, StringLength(20)] public string Code { get; set; } = "";
    [Required, StringLength(150)] public string Name { get; set; } = "";
    [StringLength(1000)] public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
    [NotMapped] public string FacultyCode { get => Code; set => Code = value; }
    [NotMapped] public string FacultyName { get => Name; set => Name = value; }
    public ICollection<Student> Students { get; set; } = new List<Student>();
    public ICollection<StudentClass> Classes { get; set; } = new List<StudentClass>();
    public ICollection<Major> Majors { get; set; } = new List<Major>();
}

public sealed class Major
{
    public int Id { get; set; }
    [Required, StringLength(30)] public string MajorCode { get; set; } = "";
    [Required, StringLength(150)] public string MajorName { get; set; } = "";
    public int FacultyId { get; set; }
    public Faculty Faculty { get; set; } = null!;
    [StringLength(1000)] public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<StudentClass> Classes { get; set; } = new List<StudentClass>();
}

public sealed class AdmissionYear
{
    public int Id { get; set; }
    [Required, StringLength(20)] public string YearCode { get; set; } = "";
    [Required, StringLength(100)] public string YearName { get; set; } = "";
    [Range(1900, 2200)] public int? EnrollmentYear { get; set; }
    public bool IsActive { get; set; } = true;
    public bool IsSample { get; set; }
    public ICollection<StudentClass> Classes { get; set; } = new List<StudentClass>();
}

public sealed class StudentClass
{
    public int Id { get; set; }
    [Required, StringLength(30)] public string Code { get; set; } = "";
    [Required, StringLength(100)] public string Name { get; set; } = "";
    [StringLength(1000)] public string? Description { get; set; }
    public int FacultyId { get; set; }
    public Faculty Faculty { get; set; } = null!;
    public int? MajorId { get; set; }
    public Major? Major { get; set; }
    public int? AdmissionYearId { get; set; }
    public AdmissionYear? AdmissionYear { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<Student> Students { get; set; } = new List<Student>();
}

public sealed class Student
{
    public int Id { get; set; }
    [Required, StringLength(30)] public string StudentNumber { get; set; } = "";
    [Required, StringLength(150)] public string FullName { get; set; } = "";
    [Range(1900, 2200)] public int EnrollmentYear { get; set; }
    [Required, StringLength(50)] public string ProgramCode { get; set; } = "";
    [StringLength(450)] public string? IdentityUserId { get; set; }
    public int FacultyId { get; set; }
    public Faculty Faculty { get; set; } = null!;
    public int? ClassId { get; set; }
    public StudentClass? Class { get; set; }
    public ICollection<StudentForeignLanguageResult> LanguageResults { get; set; } = new List<StudentForeignLanguageResult>();
    public ICollection<ForeignLanguageCertificate> Certificates { get; set; } = new List<ForeignLanguageCertificate>();
    public ICollection<ForeignLanguageExemption> Exemptions { get; set; } = new List<ForeignLanguageExemption>();
    public ICollection<ForeignLanguageEvaluation> Evaluations { get; set; } = new List<ForeignLanguageEvaluation>();
}

public sealed class ForeignLanguageStandard
{
    public int Id { get; set; }
    [Required, StringLength(40)] public string Code { get; set; } = "";
    [Required, StringLength(200)] public string Name { get; set; } = "";
    [Required, StringLength(80)] public string LanguageType { get; set; } = "";
    [Required, StringLength(80)] public string RequiredLevel { get; set; } = "";
    public int? EnrollmentYearFrom { get; set; }
    public int? EnrollmentYearTo { get; set; }
    [Required, StringLength(50)] public string ProgramCode { get; set; } = "*";
    public int Version { get; set; } = 1;
    public DateOnly EffectiveFrom { get; set; }
    public DateOnly? EffectiveTo { get; set; }
    [StringLength(300)] public string? ReferenceDocument { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<ForeignLanguageStandardDetail> Details { get; set; } = new List<ForeignLanguageStandardDetail>();
    public ICollection<ForeignLanguageEvaluation> Evaluations { get; set; } = new List<ForeignLanguageEvaluation>();
}

public sealed class ForeignLanguageStandardDetail
{
    public int Id { get; set; }
    public int StandardId { get; set; }
    public ForeignLanguageStandard Standard { get; set; } = null!;
    [Required, StringLength(80)] public string CertificateType { get; set; } = "";
    [Required, StringLength(80)] public string TestFormat { get; set; } = "";
    [Required, StringLength(80)] public string EquivalentLevel { get; set; } = "";
    [Range(0, 100)] public decimal? MinimumTotalScore { get; set; }
    [Range(0, 100)] public decimal? MinimumListeningScore { get; set; }
    [Range(0, 100)] public decimal? MinimumSpeakingScore { get; set; }
    [Range(0, 100)] public decimal? MinimumReadingScore { get; set; }
    [Range(0, 100)] public decimal? MinimumWritingScore { get; set; }
    [Range(0, 100)] public decimal? MaximumScore { get; set; }
    public ICollection<StudentForeignLanguageResult> Results { get; set; } = new List<StudentForeignLanguageResult>();
    public ICollection<ForeignLanguageCertificate> Certificates { get; set; } = new List<ForeignLanguageCertificate>();
}

public sealed class ForeignLanguageExam
{
    public int Id { get; set; }
    [Required, StringLength(160)] public string Name { get; set; } = "";
    public DateOnly ExamDate { get; set; }
    [Required, StringLength(80)] public string Format { get; set; } = "";
    public ExamStatus Status { get; set; }
    [StringLength(300)] public string? Location { get; set; }
    public ICollection<StudentForeignLanguageResult> Results { get; set; } = new List<StudentForeignLanguageResult>();
}

public sealed class StudentForeignLanguageResult
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int ExamId { get; set; }
    public ForeignLanguageExam Exam { get; set; } = null!;
    public int StandardDetailId { get; set; }
    public ForeignLanguageStandardDetail StandardDetail { get; set; } = null!;
    [Range(0, 100)] public decimal? TotalScore { get; set; }
    [Range(0, 100)] public decimal? ListeningScore { get; set; }
    [Range(0, 100)] public decimal? SpeakingScore { get; set; }
    [Range(0, 100)] public decimal? ReadingScore { get; set; }
    [Range(0, 100)] public decimal? WritingScore { get; set; }
    public bool IsPassed { get; set; }
    public bool IsVoided { get; set; }
    [StringLength(500)] public string? VoidReason { get; set; }
    [StringLength(450)] public string? VoidedByUserId { get; set; }
    public DateTimeOffset? VoidedAt { get; set; }
    public DateTimeOffset RecordedAt { get; set; } = DateTimeOffset.UtcNow;
    [StringLength(450)] public string? RecordedByUserId { get; set; }
}

public sealed class ForeignLanguageCertificate
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int StandardDetailId { get; set; }
    public ForeignLanguageStandardDetail StandardDetail { get; set; } = null!;
    [Required, StringLength(100)] public string CertificateNumber { get; set; } = "";
    [Required, StringLength(150)] public string IssuingOrganization { get; set; } = "";
    public DateOnly IssuedOn { get; set; }
    public DateOnly? ExpiresOn { get; set; }
    [Required, StringLength(400)] public string EvidencePath { get; set; } = "";
    public DateTimeOffset SubmittedAt { get; set; } = DateTimeOffset.UtcNow;
    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;
    public bool IsVerified { get; set; }
    public bool IsVoided { get; set; }
    [StringLength(450)] public string? ReviewedByUserId { get; set; }
    public DateTimeOffset? ReviewedAt { get; set; }
    [StringLength(500)] public string? ReviewNote { get; set; }
}

public sealed class ForeignLanguageExemption
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    [Required, StringLength(1000)] public string Reason { get; set; } = "";
    [Required, StringLength(500)] public string LegalBasis { get; set; } = "";
    [Required, StringLength(400)] public string EvidencePath { get; set; } = "";
    public DateTimeOffset SubmittedAt { get; set; } = DateTimeOffset.UtcNow;
    public ApprovalStatus Status { get; set; } = ApprovalStatus.Pending;
    public bool IsVoided { get; set; }
    [StringLength(450)] public string? ApprovedByUserId { get; set; }
    public DateTimeOffset? ApprovedAt { get; set; }
    [StringLength(500)] public string? DecisionNote { get; set; }
}

public sealed class ForeignLanguageEvaluation
{
    public long Id { get; set; }
    public int StudentId { get; set; }
    public Student Student { get; set; } = null!;
    public int StandardId { get; set; }
    public ForeignLanguageStandard Standard { get; set; } = null!;
    public Guid EvaluationBatchId { get; set; }
    public EvaluationStatus Status { get; set; }
    [Required, StringLength(1000)] public string Explanation { get; set; } = "";
    public DateTimeOffset EvaluatedAt { get; set; } = DateTimeOffset.UtcNow;
    [StringLength(450)] public string? EvaluatedByUserId { get; set; }
}

public sealed class AuditLog
{
    public long Id { get; set; }
    [Required, StringLength(100)] public string Action { get; set; } = "";
    [Required, StringLength(100)] public string EntityName { get; set; } = "";
    [StringLength(100)] public string? EntityKey { get; set; }
    [StringLength(450)] public string? UserId { get; set; }
    public DateTimeOffset OccurredAt { get; set; } = DateTimeOffset.UtcNow;
    [StringLength(1000)] public string? Details { get; set; }
    [NotMapped, JsonIgnore] public object? RelatedEntity { get; set; }
}
