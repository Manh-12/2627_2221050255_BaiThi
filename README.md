# HUMG Foreign Language Output Standard Management

The existing .NET console starter has been extended in place to ASP.NET Core MVC. It uses EF Core with SQLite and ASP.NET Core Identity. `Database.MigrateAsync()` applies additive migrations at startup; uploaded evidence is stored outside `wwwroot` under `App_Data\evidence` and is served only through an authorized controller action.

## Run

From this project directory:

```powershell
dotnet restore
dotnet run
```

For the first administrator, set both environment variables before starting the application. Do not put the password in source control:

```powershell
$env:BootstrapAdmin__Email = "admin@example.invalid"
$env:BootstrapAdmin__Password = "<strong unique password>"
dotnet run
```

The application creates the configured user only when that email does not exist and assigns the `Admin` role. It also creates the `Admin`, `TrainingOffice`, `LanguageCenter`, `Faculty`, `Lecturer`, and `Student` roles. Additional accounts can use the Identity registration page; an administrator must assign their application role and (for faculty/lecturer accounts) a `facultyId` claim.

The default SQLite database is `foreign-language.db` in the application working directory. Override `ConnectionStrings__DefaultConnection` to choose another location.

## Data and workflow

- Standards are versioned by `(Code, Version)`. Rules are selected from active records whose validity dates, intake year, and program match the student.
- Each standard detail stores certificate/test type, equivalent level, optional total and skill thresholds, and maximum score. A result cannot pass when no minimum threshold is configured.
- Certificate approval is the only workflow that sets `IsVerified`; evaluations only use approved, verified, unexpired certificates.
- Exemption approval and certificate approval trigger a new evaluation snapshot. Earlier evaluations and voided result/evidence records remain in the database with audit entries.
- Faculty and lecturer data access requires a `facultyId` claim. Student data access uses the linked Identity user ID.
- Excel import expects an `.xlsx` worksheet with columns `StudentNumber`, `ExamId`, `StandardDetailId`, `TotalScore`, `ListeningScore`, `SpeakingScore`, `ReadingScore`, and `WritingScore`. The entire workbook is validated before any rows are committed.

## Academic catalog

Users in the `Admin` and `TrainingOffice` roles can open **Danh mục đào tạo** to manage faculties, majors, admission years, and administrative classes. A class must reference an active major and admission year, and its faculty is derived from the major. Student records assigned to a linked class use the class's faculty, major code, and (when known) admission year; unlinked legacy classes continue to use their existing student fields until they are normalized.

The startup seed inserts the 12 requested faculty entries and K65–K70 as sample admission years, idempotently. The faculty seed labels itself as needing confirmation against HUMG's current organization. No major or class is fabricated; import only verified records. Catalog Excel templates are available on the catalog page. Imports support insert-only or update-by-code, show row-level validation before confirmation, and apply as a transaction. The new migration makes class-to-major and class-to-admission-year foreign keys nullable so existing class data is preserved while it is being linked.

Run `dotnet ef migrations list` to inspect migrations. `20261225073629_AddAcademicCatalog` adds faculty/class metadata, the `Majors` and `AdmissionYears` tables, indexes, and restrictive foreign keys without dropping existing records. As with other EF migrations, its `Down` method is a rollback and removes the newly introduced schema.
