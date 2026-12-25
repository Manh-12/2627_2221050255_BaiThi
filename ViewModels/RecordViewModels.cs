using System.ComponentModel.DataAnnotations;
using _2627_2221050255_BaiThi.Models;
using Microsoft.AspNetCore.Http;

namespace _2627_2221050255_BaiThi.ViewModels;

public sealed class VoidResultVm
{
    public int Id { get; set; }
    [Required, StringLength(500)] public string Reason { get; set; } = "";
}

public sealed class EvidenceRecordEditVm
{
    public int? Id { get; set; }
    [Required] public int StudentId { get; set; }
    [Required, StringLength(1000)] public string Reason { get; set; } = "";
    [Required, StringLength(500)] public string LegalBasis { get; set; } = "";
    public IFormFile? Evidence { get; set; }
}

public sealed class ForeignLanguageResultRowVm
{
    public int Id { get; set; }
    public string StudentNumber { get; set; } = "";
    public string StudentName { get; set; } = "";
    public string ExamName { get; set; } = "";
    public string StandardCode { get; set; } = "";
    public string CertificateType { get; set; } = "";
    public decimal? TotalScore { get; set; }
    public decimal? ListeningScore { get; set; }
    public decimal? SpeakingScore { get; set; }
    public decimal? ReadingScore { get; set; }
    public decimal? WritingScore { get; set; }
    public bool IsPassed { get; set; }
    public DateTimeOffset RecordedAt { get; set; }
}

public sealed class EvidenceRowVm
{
    public int Id { get; set; }
    public int StudentId { get; set; }
    public string StudentNumber { get; set; } = "";
    public string StudentName { get; set; } = "";
    public string Type { get; set; } = "";
    public string EvidenceName { get; set; } = "";
    public DateTimeOffset? CreatedAt { get; set; }
    public ApprovalStatus Status { get; set; }
    public string? ReviewNote { get; set; }
}
