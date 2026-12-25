using _2627_2221050255_BaiThi.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace _2627_2221050255_BaiThi.Data;

public sealed class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<IdentityUser>(options)
{
    public DbSet<Faculty> Faculties => Set<Faculty>();
    public DbSet<Major> Majors => Set<Major>();
    public DbSet<AdmissionYear> AdmissionYears => Set<AdmissionYear>();
    public DbSet<StudentClass> Classes => Set<StudentClass>();
    public DbSet<Student> Students => Set<Student>();
    public DbSet<ForeignLanguageStandard> ForeignLanguageStandards => Set<ForeignLanguageStandard>();
    public DbSet<ForeignLanguageStandardDetail> ForeignLanguageStandardDetails => Set<ForeignLanguageStandardDetail>();
    public DbSet<ForeignLanguageExam> ForeignLanguageExams => Set<ForeignLanguageExam>();
    public DbSet<StudentForeignLanguageResult> StudentForeignLanguageResults => Set<StudentForeignLanguageResult>();
    public DbSet<ForeignLanguageCertificate> ForeignLanguageCertificates => Set<ForeignLanguageCertificate>();
    public DbSet<ForeignLanguageExemption> ForeignLanguageExemptions => Set<ForeignLanguageExemption>();
    public DbSet<ForeignLanguageEvaluation> ForeignLanguageEvaluations => Set<ForeignLanguageEvaluation>();
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        SaveChangesAsync(true, cancellationToken);

    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var linkedAudits = ChangeTracker.Entries<AuditLog>()
            .Where(x => x.State == EntityState.Added && x.Entity.RelatedEntity is not null)
            .Select(x => x.Entity)
            .ToList();
        var affected = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        var keyChanged = false;
        foreach (var audit in linkedAudits)
        {
            var entity = audit.RelatedEntity!;
            var key = entity.GetType().GetProperty("Id")?.GetValue(entity)?.ToString();
            if (!string.IsNullOrWhiteSpace(key) && audit.EntityKey != key)
            {
                audit.EntityKey = key;
                audit.RelatedEntity = null;
                keyChanged = true;
            }
        }
        if (keyChanged)
            affected += await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        return affected;
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<Faculty>().HasIndex(x => x.Code).IsUnique();
        builder.Entity<Faculty>().Property(x => x.IsActive).HasDefaultValue(true);
        builder.Entity<Faculty>().Property(x => x.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Entity<Major>().HasIndex(x => x.MajorCode).IsUnique();
        builder.Entity<Major>().HasIndex(x => new { x.FacultyId, x.IsActive });
        builder.Entity<Major>().HasOne(x => x.Faculty).WithMany(x => x.Majors).HasForeignKey(x => x.FacultyId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<AdmissionYear>().HasIndex(x => x.YearCode).IsUnique();
        builder.Entity<AdmissionYear>().Property(x => x.IsActive).HasDefaultValue(true);
        builder.Entity<AdmissionYear>().Property(x => x.IsSample).HasDefaultValue(false);
        builder.Entity<StudentClass>().HasIndex(x => x.Code).IsUnique();
        builder.Entity<StudentClass>().HasOne(x => x.Faculty).WithMany(x => x.Classes).HasForeignKey(x => x.FacultyId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<StudentClass>().HasOne(x => x.Major).WithMany(x => x.Classes).HasForeignKey(x => x.MajorId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<StudentClass>().HasOne(x => x.AdmissionYear).WithMany(x => x.Classes).HasForeignKey(x => x.AdmissionYearId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<StudentClass>().HasIndex(x => new { x.MajorId, x.AdmissionYearId, x.IsActive });
        builder.Entity<StudentClass>().Property(x => x.IsActive).HasDefaultValue(true);
        builder.Entity<Student>().HasIndex(x => x.StudentNumber).IsUnique();
        builder.Entity<Student>().HasIndex(x => x.IdentityUserId).IsUnique();
        builder.Entity<Student>().HasOne(x => x.Faculty).WithMany(x => x.Students).HasForeignKey(x => x.FacultyId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Student>().HasOne(x => x.Class).WithMany(x => x.Students).HasForeignKey(x => x.ClassId).OnDelete(DeleteBehavior.SetNull);

        builder.Entity<ForeignLanguageStandard>().HasIndex(x => new { x.Code, x.Version }).IsUnique();
        builder.Entity<ForeignLanguageStandard>().HasIndex(x => new { x.IsActive, x.EffectiveFrom, x.EffectiveTo, x.ProgramCode, x.EnrollmentYearFrom, x.EnrollmentYearTo });
        builder.Entity<ForeignLanguageStandard>().ToTable(t => t.HasCheckConstraint("CK_LanguageStandard_YearRange", "EnrollmentYearFrom IS NULL OR EnrollmentYearTo IS NULL OR EnrollmentYearFrom <= EnrollmentYearTo"));
        builder.Entity<ForeignLanguageStandard>().ToTable(t => t.HasCheckConstraint("CK_LanguageStandard_DateRange", "EffectiveTo IS NULL OR EffectiveFrom <= EffectiveTo"));
        builder.Entity<ForeignLanguageStandardDetail>().HasOne(x => x.Standard).WithMany(x => x.Details).HasForeignKey(x => x.StandardId).OnDelete(DeleteBehavior.Cascade);
        builder.Entity<ForeignLanguageStandardDetail>().HasIndex(x => new { x.StandardId, x.CertificateType, x.TestFormat }).IsUnique();
        builder.Entity<ForeignLanguageStandardDetail>().ToTable(t => t.HasCheckConstraint("CK_LanguageDetail_ScoreRange", "MaximumScore IS NULL OR ((MinimumTotalScore IS NULL OR MinimumTotalScore <= MaximumScore) AND (MinimumListeningScore IS NULL OR MinimumListeningScore <= MaximumScore) AND (MinimumSpeakingScore IS NULL OR MinimumSpeakingScore <= MaximumScore) AND (MinimumReadingScore IS NULL OR MinimumReadingScore <= MaximumScore) AND (MinimumWritingScore IS NULL OR MinimumWritingScore <= MaximumScore))"));

        builder.Entity<ForeignLanguageExam>().HasIndex(x => new { x.ExamDate, x.Status });
        builder.Entity<StudentForeignLanguageResult>().HasIndex(x => new { x.StudentId, x.ExamId }).IsUnique().HasFilter("\"IsVoided\" = 0");
        builder.Entity<StudentForeignLanguageResult>().HasIndex(x => new { x.StudentId, x.StandardDetailId });
        builder.Entity<StudentForeignLanguageResult>().HasOne(x => x.Student).WithMany(x => x.LanguageResults).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<StudentForeignLanguageResult>().HasOne(x => x.Exam).WithMany(x => x.Results).HasForeignKey(x => x.ExamId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<StudentForeignLanguageResult>().HasOne(x => x.StandardDetail).WithMany(x => x.Results).HasForeignKey(x => x.StandardDetailId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ForeignLanguageCertificate>().HasIndex(x => new { x.StudentId, x.CertificateNumber }).IsUnique().HasFilter("\"IsVoided\" = 0");
        builder.Entity<ForeignLanguageCertificate>().HasIndex(x => new { x.StudentId, x.Status, x.IsVerified, x.ExpiresOn, x.IsVoided });
        builder.Entity<ForeignLanguageCertificate>().HasOne(x => x.Student).WithMany(x => x.Certificates).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ForeignLanguageCertificate>().HasOne(x => x.StandardDetail).WithMany(x => x.Certificates).HasForeignKey(x => x.StandardDetailId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ForeignLanguageExemption>().HasIndex(x => new { x.StudentId, x.Status, x.IsVoided });
        builder.Entity<ForeignLanguageExemption>().HasOne(x => x.Student).WithMany(x => x.Exemptions).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ForeignLanguageEvaluation>().HasIndex(x => new { x.StudentId, x.EvaluationBatchId });
        builder.Entity<ForeignLanguageEvaluation>().HasIndex(x => new { x.StudentId, x.StandardId, x.EvaluatedAt });
        builder.Entity<ForeignLanguageEvaluation>().HasOne(x => x.Student).WithMany(x => x.Evaluations).HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<ForeignLanguageEvaluation>().HasOne(x => x.Standard).WithMany(x => x.Evaluations).HasForeignKey(x => x.StandardId).OnDelete(DeleteBehavior.Restrict);

        builder.Entity<ForeignLanguageExam>().Property(x => x.Status).HasConversion<string>();
        builder.Entity<ForeignLanguageCertificate>().Property(x => x.Status).HasConversion<string>();
        builder.Entity<ForeignLanguageExemption>().Property(x => x.Status).HasConversion<string>();
        builder.Entity<ForeignLanguageEvaluation>().Property(x => x.Status).HasConversion<string>();
    }
}
