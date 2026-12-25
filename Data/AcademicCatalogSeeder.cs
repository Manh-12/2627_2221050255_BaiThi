using _2627_2221050255_BaiThi.Models;
using Microsoft.EntityFrameworkCore;

namespace _2627_2221050255_BaiThi.Data;

public static class AcademicCatalogSeeder
{
    private static readonly (string Code, string Name)[] HumgFaculties =
    [
        ("CNTT", "Khoa Công nghệ thông tin"),
        ("CĐ", "Khoa Cơ - Điện"),
        ("DK", "Khoa Dầu khí và Năng lượng"),
        ("GDQP", "Khoa Giáo dục Quốc phòng"),
        ("KHCB", "Khoa Khoa học cơ bản"),
        ("KHKTĐC", "Khoa Khoa học và Kỹ thuật Địa chất"),
        ("KTQTKD", "Khoa Kinh tế và Quản trị kinh doanh"),
        ("LLCT", "Khoa Lý luận chính trị"),
        ("MO", "Khoa Mỏ"),
        ("MT", "Khoa Môi trường"),
        ("TDBDQLDD", "Khoa Trắc địa - Bản đồ và Quản lý đất đai"),
        ("XD", "Khoa Xây dựng")
    ];

    public static async Task SeedAsync(ApplicationDbContext db, CancellationToken cancellationToken = default)
    {
        var existingFacultyCodes = await db.Faculties.Select(x => x.Code).ToListAsync(cancellationToken);
        foreach (var (code, name) in HumgFaculties)
        {
            if (existingFacultyCodes.Contains(code, StringComparer.OrdinalIgnoreCase))
                continue;

            db.Faculties.Add(new Faculty
            {
                Code = code,
                Name = name,
                Description = "Dữ liệu seed khởi tạo; cần đối chiếu cơ cấu tổ chức HUMG hiện hành trước khi vận hành chính thức.",
                IsActive = true
            });
        }

        var existingYearCodes = await db.AdmissionYears.Select(x => x.YearCode).ToListAsync(cancellationToken);
        for (var number = 65; number <= 70; number++)
        {
            var code = $"K{number}";
            if (existingYearCodes.Contains(code, StringComparer.OrdinalIgnoreCase))
                continue;

            db.AdmissionYears.Add(new AdmissionYear
            {
                YearCode = code,
                YearName = $"{code} (dữ liệu mẫu)",
                EnrollmentYear = null,
                IsActive = true,
                IsSample = true
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
