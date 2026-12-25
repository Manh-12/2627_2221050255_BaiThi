using System.ComponentModel.DataAnnotations;

namespace _2627_2221050255_BaiThi.ViewModels;

public sealed class FacultyCatalogEditVm
{
    public int? Id { get; set; }
    [Required, StringLength(20)] public string FacultyCode { get; set; } = "";
    [Required, StringLength(150)] public string FacultyName { get; set; } = "";
    [StringLength(1000)] public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class MajorEditVm
{
    public int? Id { get; set; }
    [Required, StringLength(30)] public string MajorCode { get; set; } = "";
    [Required, StringLength(150)] public string MajorName { get; set; } = "";
    [Range(1, int.MaxValue)] public int FacultyId { get; set; }
    [StringLength(1000)] public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class AdmissionYearEditVm
{
    public int? Id { get; set; }
    [Required, StringLength(20)] public string YearCode { get; set; } = "";
    [Required, StringLength(100)] public string YearName { get; set; } = "";
    [Range(1900, 2200)] public int? EnrollmentYear { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class CatalogClassEditVm
{
    public int? Id { get; set; }
    [Required, StringLength(30)] public string ClassCode { get; set; } = "";
    [Required, StringLength(100)] public string ClassName { get; set; } = "";
    [Range(1, int.MaxValue)] public int MajorId { get; set; }
    [Range(1, int.MaxValue)] public int AdmissionYearId { get; set; }
    [StringLength(1000)] public string? Description { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class StructureImportPreviewVm
{
    public required string Type { get; init; }
    public required IReadOnlyList<StructureImportRowVm> Rows { get; init; }
    public int ValidCount => Rows.Count(x => x.Errors.Count == 0);
    public int ErrorCount => Rows.Count(x => x.Errors.Count != 0);
}

public sealed class StructureImportRowVm
{
    public required int RowNumber { get; init; }
    public required string Code { get; init; }
    public required string Name { get; init; }
    public string? FacultyCode { get; init; }
    public string? MajorCode { get; init; }
    public string? YearCode { get; init; }
    public int? EnrollmentYear { get; init; }
    public string? Description { get; init; }
    public bool IsActive { get; init; } = true;
    public List<string> Errors { get; init; } = [];
}
