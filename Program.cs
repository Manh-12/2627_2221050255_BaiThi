using _2627_2221050255_BaiThi.Data;
using _2627_2221050255_BaiThi.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=foreign-language.db";

builder.Services.AddDbContext<ApplicationDbContext>(options => options.UseSqlite(connectionString));
builder.Services.AddDefaultIdentity<IdentityUser>(options =>
    {
        options.SignIn.RequireConfirmedAccount = false;
        options.Password.RequiredLength = 10;
        options.Password.RequireDigit = true;
        options.Password.RequireUppercase = true;
    })
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();
builder.Services.AddRazorPages();
builder.Services.AddScoped<IForeignLanguageEvaluationService, ForeignLanguageEvaluationService>();
builder.Services.AddScoped<IStudentScopeService, StudentScopeService>();
builder.Services.AddScoped<IEvidenceStorage, EvidenceStorage>();
builder.Services.AddScoped<IAcademicCatalogService, AcademicCatalogService>();
builder.Services.AddAuthorization(options =>
{
    options.AddPolicy("ManageAcademicStructure", policy =>
        policy.RequireRole("Admin", "TrainingOffice"));
    options.AddPolicy("ManageLanguageStandards", policy =>
        policy.RequireRole("Admin", "TrainingOffice", "LanguageCenter"));
    options.AddPolicy("ManageLanguageRecords", policy =>
        policy.RequireRole("Admin", "TrainingOffice", "LanguageCenter", "Faculty", "Lecturer"));
});

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/ForeignLanguage/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllerRoute(name: "default", pattern: "{controller=ForeignLanguage}/{action=Index}/{id?}");
app.MapRazorPages();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
    await db.Database.MigrateAsync();
    await AcademicCatalogSeeder.SeedAsync(db);
    var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
    foreach (var role in new[] { "Admin", "TrainingOffice", "LanguageCenter", "Faculty", "Lecturer", "Student" })
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            var result = await roleManager.CreateAsync(new IdentityRole(role));
            if (!result.Succeeded)
            {
                throw new InvalidOperationException($"Could not create role '{role}': {string.Join("; ", result.Errors.Select(error => error.Description))}");
            }
        }
    }

    var bootstrapEmail = app.Configuration["BootstrapAdmin:Email"];
    var bootstrapPassword = app.Configuration["BootstrapAdmin:Password"];
    if (!string.IsNullOrWhiteSpace(bootstrapEmail) || !string.IsNullOrWhiteSpace(bootstrapPassword))
    {
        if (string.IsNullOrWhiteSpace(bootstrapEmail) || string.IsNullOrWhiteSpace(bootstrapPassword))
            throw new InvalidOperationException("Set both BootstrapAdmin:Email and BootstrapAdmin:Password to bootstrap the first administrator.");
        var administrator = await userManager.FindByEmailAsync(bootstrapEmail);
        if (administrator is null)
        {
            administrator = new IdentityUser { UserName = bootstrapEmail, Email = bootstrapEmail, EmailConfirmed = true };
            var createResult = await userManager.CreateAsync(administrator, bootstrapPassword);
            if (!createResult.Succeeded)
                throw new InvalidOperationException($"Could not create bootstrap administrator: {string.Join("; ", createResult.Errors.Select(error => error.Description))}");
        }
        if (!await userManager.IsInRoleAsync(administrator, "Admin"))
        {
            var roleResult = await userManager.AddToRoleAsync(administrator, "Admin");
            if (!roleResult.Succeeded)
                throw new InvalidOperationException($"Could not assign the administrator role: {string.Join("; ", roleResult.Errors.Select(error => error.Description))}");
        }
    }
}

await app.RunAsync();
