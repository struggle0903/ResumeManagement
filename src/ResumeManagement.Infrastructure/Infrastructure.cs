using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ResumeManagement.Application;
using ResumeManagement.Domain;

namespace ResumeManagement.Infrastructure;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<SysUser> Users => Set<SysUser>();
    public DbSet<SysRole> Roles => Set<SysRole>();
    public DbSet<SysPermission> Permissions => Set<SysPermission>();
    public DbSet<SysUserRole> UserRoles => Set<SysUserRole>();
    public DbSet<SysRolePermission> RolePermissions => Set<SysRolePermission>();
    public DbSet<Resume> Resumes => Set<Resume>();
    public DbSet<ResumeEducation> ResumeEducations => Set<ResumeEducation>();
    public DbSet<ResumeWork> ResumeWorks => Set<ResumeWork>();
    public DbSet<ResumeProject> ResumeProjects => Set<ResumeProject>();
    public DbSet<ResumeProjectImage> ResumeProjectImages => Set<ResumeProjectImage>();
    public DbSet<ResumeSkill> ResumeSkills => Set<ResumeSkill>();
    public DbSet<FileAsset> FileAssets => Set<FileAsset>();
    public DbSet<ShareLink> ShareLinks => Set<ShareLink>();
    public DbSet<AccessLog> AccessLogs => Set<AccessLog>();
    public DbSet<OperationLog> OperationLogs => Set<OperationLog>();
    public DbSet<SysConfig> Configs => Set<SysConfig>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<SysUser>(b =>
        {
            b.ToTable("sys_user");
            b.HasIndex(x => x.Username).IsUnique();
            b.Property(x => x.Username).HasMaxLength(64);
            b.Property(x => x.PasswordHash).HasMaxLength(255);
        });

        modelBuilder.Entity<SysRole>(b =>
        {
            b.ToTable("sys_role");
            b.HasIndex(x => x.Code).IsUnique();
            b.Property(x => x.Code).HasMaxLength(64);
        });

        modelBuilder.Entity<SysPermission>(b =>
        {
            b.ToTable("sys_permission");
            b.HasIndex(x => x.Code).IsUnique();
            b.HasIndex(x => x.ParentId);
            b.Property(x => x.Code).HasMaxLength(128);
        });

        modelBuilder.Entity<SysUserRole>(b =>
        {
            b.ToTable("sys_user_role");
            b.HasIndex(x => new { x.UserId, x.RoleId }).IsUnique();
        });

        modelBuilder.Entity<SysRolePermission>(b =>
        {
            b.ToTable("sys_role_permission");
            b.HasIndex(x => new { x.RoleId, x.PermissionId }).IsUnique();
        });

        modelBuilder.Entity<Resume>(b =>
        {
            b.ToTable("resume");
            b.HasIndex(x => x.OwnerUserId);
            b.HasIndex(x => x.Status);
            b.HasIndex(x => x.DisplayName);
            b.Property(x => x.WorkYears).HasPrecision(4, 1);
        });

        modelBuilder.Entity<ResumeEducation>(b =>
        {
            b.ToTable("resume_education");
            b.HasIndex(x => x.ResumeId);
        });

        modelBuilder.Entity<ResumeWork>(b =>
        {
            b.ToTable("resume_work");
            b.HasIndex(x => x.ResumeId);
        });

        modelBuilder.Entity<ResumeProject>(b =>
        {
            b.ToTable("resume_project");
            b.HasIndex(x => x.ResumeId);
        });

        modelBuilder.Entity<ResumeProjectImage>(b =>
        {
            b.ToTable("resume_project_image");
            b.HasIndex(x => x.ProjectId);
            b.HasIndex(x => x.FileId);
        });

        modelBuilder.Entity<ResumeSkill>(b =>
        {
            b.ToTable("resume_skill");
            b.HasIndex(x => x.ResumeId);
        });

        modelBuilder.Entity<FileAsset>(b =>
        {
            b.ToTable("file_asset");
            b.HasIndex(x => x.StorageKey).IsUnique();
            b.HasIndex(x => x.FileCategory);
        });

        modelBuilder.Entity<ShareLink>(b =>
        {
            b.ToTable("share_link");
            b.HasIndex(x => x.ResumeId);
            b.HasIndex(x => x.TokenHash);
            b.HasIndex(x => x.ShortCode).IsUnique();
            b.HasIndex(x => new { x.Status, x.ExpiresAt });
        });

        modelBuilder.Entity<AccessLog>(b =>
        {
            b.ToTable("access_log");
            b.HasIndex(x => x.ShareLinkId);
            b.HasIndex(x => x.ResumeId);
            b.HasIndex(x => x.AccessTime);
            b.HasIndex(x => x.IpAddress);
        });

        modelBuilder.Entity<OperationLog>(b =>
        {
            b.ToTable("operation_log");
            b.HasIndex(x => x.UserId);
            b.HasIndex(x => new { x.Module, x.Action });
            b.HasIndex(x => new { x.TargetType, x.TargetId });
            b.HasIndex(x => x.CreatedAt);
        });

        modelBuilder.Entity<SysConfig>(b =>
        {
            b.ToTable("sys_config");
            b.HasIndex(x => x.ConfigKey).IsUnique();
        });
    }
}

public static class InfrastructureRegistration
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var connectionString = configuration.GetConnectionString("DefaultConnection") ?? "Data Source=resume-management.db";
        services.AddDbContext<AppDbContext>(options => options.UseSqlite(connectionString));
        services.AddScoped<IPasswordHasher, Pbkdf2PasswordHasher>();
        services.AddScoped<IFileStorage, LocalFileStorage>();
        services.AddScoped<IResumePdfService, QuestPdfResumePdfService>();
        return services;
    }
}

public class Pbkdf2PasswordHasher : IPasswordHasher
{
    private const int SaltSize = 16;
    private const int KeySize = 32;
    private const int Iterations = 210_000;

    public string Hash(string password)
    {
        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var key = Rfc2898DeriveBytes.Pbkdf2(password, salt, Iterations, HashAlgorithmName.SHA256, KeySize);
        return $"PBKDF2${Iterations}${Convert.ToBase64String(salt)}${Convert.ToBase64String(key)}";
    }

    public bool Verify(string password, string passwordHash)
    {
        var parts = passwordHash.Split('$');
        if (parts.Length != 4 || parts[0] != "PBKDF2" || !int.TryParse(parts[1], out var iterations))
        {
            return false;
        }

        var salt = Convert.FromBase64String(parts[2]);
        var expected = Convert.FromBase64String(parts[3]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(password, salt, iterations, HashAlgorithmName.SHA256, expected.Length);
        return CryptographicOperations.FixedTimeEquals(actual, expected);
    }
}

public static class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext db, IPasswordHasher passwordHasher, CancellationToken cancellationToken = default)
    {
        await db.Database.EnsureCreatedAsync(cancellationToken);

        var permissions = new[]
        {
            "system:user:list", "system:user:create", "system:user:update", "system:user:delete", "system:user:reset-password",
            "system:role:list", "system:role:create", "system:role:update", "system:role:delete", "system:role:assign-permission",
            "system:permission:list",
            "resume:list", "resume:create", "resume:update", "resume:delete", "resume:publish", "resume:export-pdf",
            "resume:project:create", "resume:project:update", "resume:project:delete",
            "file:upload", "file:delete",
            "share:link:list", "share:link:create", "share:link:revoke",
            "audit:operation:view", "audit:access:view"
        };

        foreach (var code in permissions)
        {
            if (!await db.Permissions.AnyAsync(x => x.Code == code, cancellationToken))
            {
                db.Permissions.Add(new SysPermission
                {
                    Code = code,
                    Name = code,
                    Type = "API",
                    Status = 1
                });
            }
        }

        await db.SaveChangesAsync(cancellationToken);

        var superRole = await db.Roles.FirstOrDefaultAsync(x => x.Code == "SUPER_ADMIN", cancellationToken);
        if (superRole is null)
        {
            superRole = new SysRole
            {
                Code = "SUPER_ADMIN",
                Name = "超级管理员",
                Description = "拥有系统全部权限",
                Status = 1
            };
            db.Roles.Add(superRole);
            await db.SaveChangesAsync(cancellationToken);
        }

        var allPermissionIds = await db.Permissions.Select(x => x.Id).ToListAsync(cancellationToken);
        var existingPermissionIds = await db.RolePermissions
            .Where(x => x.RoleId == superRole.Id)
            .Select(x => x.PermissionId)
            .ToListAsync(cancellationToken);

        foreach (var permissionId in allPermissionIds.Except(existingPermissionIds))
        {
            db.RolePermissions.Add(new SysRolePermission { RoleId = superRole.Id, PermissionId = permissionId });
        }

        var admin = await db.Users.FirstOrDefaultAsync(x => x.Username == "胡国芳", cancellationToken);
        if (admin is null)
        {
            admin = new SysUser
            {
                Username = "胡国芳",
                RealName = "胡国芳",
                PasswordHash = passwordHasher.Hash("andy@930!."),
                Status = 1
            };
            db.Users.Add(admin);
            await db.SaveChangesAsync(cancellationToken);
        }

        if (!await db.UserRoles.AnyAsync(x => x.UserId == admin.Id && x.RoleId == superRole.Id, cancellationToken))
        {
            db.UserRoles.Add(new SysUserRole { UserId = admin.Id, RoleId = superRole.Id });
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}

public class LocalFileStorage(IConfiguration configuration) : IFileStorage
{
    private readonly string _root = Path.GetFullPath(configuration["Storage:Root"] ?? Path.Combine(AppContext.BaseDirectory, "uploads"));

    public async Task<FileAsset> SaveAsync(Stream stream, string originalName, string contentType, string category, long? uploadedBy, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(_root);
        var extension = Path.GetExtension(originalName).ToLowerInvariant();
        var key = $"{category.ToLowerInvariant()}/{DateTime.UtcNow:yyyyMMdd}/{Guid.NewGuid():N}{extension}";
        var fullPath = Path.Combine(_root, key.Replace('/', Path.DirectorySeparatorChar));
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);

        await using var target = File.Create(fullPath);
        await stream.CopyToAsync(target, cancellationToken);

        return new FileAsset
        {
            StorageKey = key,
            OriginalName = originalName,
            ContentType = contentType,
            FileSize = target.Length,
            FileCategory = category,
            Url = $"/api/files/by-key/{Uri.EscapeDataString(key)}",
            UploadedBy = uploadedBy
        };
    }

    public Task<Stream> OpenReadAsync(FileAsset file, CancellationToken cancellationToken)
    {
        var path = Path.Combine(_root, file.StorageKey.Replace('/', Path.DirectorySeparatorChar));
        Stream stream = File.OpenRead(path);
        return Task.FromResult(stream);
    }

    public Task DeleteAsync(FileAsset file, CancellationToken cancellationToken)
    {
        var path = Path.Combine(_root, file.StorageKey.Replace('/', Path.DirectorySeparatorChar));
        if (File.Exists(path))
        {
            File.Delete(path);
        }

        file.DeletedAt = DateTime.UtcNow;
        return Task.CompletedTask;
    }
}

public class QuestPdfResumePdfService(IFileStorage fileStorage) : IResumePdfService
{
    public async Task<byte[]> GenerateAsync(Resume resume, CancellationToken cancellationToken)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        byte[]? avatarBytes = null;

        if (resume.AvatarFile is not null)
        {
            await using var stream = await fileStorage.OpenReadAsync(resume.AvatarFile, cancellationToken);
            using var memory = new MemoryStream();
            await stream.CopyToAsync(memory, cancellationToken);
            avatarBytes = memory.ToArray();
        }

        return Document.Create(container =>
        {
            container.Page(page =>
            {
                page.Margin(32);
                page.Size(PageSizes.A4);
                page.DefaultTextStyle(x => x.FontSize(10));
                page.Header().Row(row =>
                {
                    row.RelativeItem().Column(col =>
                    {
                        col.Item().Text(resume.DisplayName).FontSize(24).Bold();
                        col.Item().Text(resume.Title).FontSize(13).FontColor(Colors.Grey.Darken2);
                        col.Item().Text($"{resume.City}  {resume.Phone}  {resume.Email}".Trim()).FontColor(Colors.Grey.Darken2);
                    });
                    if (avatarBytes is not null)
                    {
                        row.ConstantItem(72).Height(72).Image(avatarBytes).FitArea();
                    }
                });

                page.Content().PaddingTop(18).Column(col =>
                {
                    Section(col, "自我评价", resume.Summary);
                    Section(col, "教育经历", string.Join("\n", resume.Educations.OrderBy(x => x.SortOrder).Select(x => $"{x.School} {x.Major} {x.Degree} {FormatRange(x.StartDate, x.EndDate)}\n{x.Description}")));
                    Section(col, "工作经历", string.Join("\n\n", resume.Works.OrderBy(x => x.SortOrder).Select(x => $"{x.Company} {x.Position} {FormatRange(x.StartDate, x.EndDate)}\n{x.Description}")));
                    Section(col, "项目经历", string.Join("\n\n", resume.Projects.OrderBy(x => x.SortOrder).Select(x => $"{x.Name} {x.Role} {FormatRange(x.StartDate, x.EndDate)}\n技术栈：{x.TechStack}\n{x.Description}")));
                    Section(col, "技能", string.Join(" / ", resume.Skills.OrderBy(x => x.SortOrder).Select(x => $"{x.Name}({x.Level}/5)")));
                });
            });
        }).GeneratePdf();
    }

    private static string FormatRange(DateOnly? start, DateOnly? end)
    {
        return $"{start?.ToString("yyyy-MM") ?? ""} - {end?.ToString("yyyy-MM") ?? "至今"}";
    }

    private static void Section(ColumnDescriptor col, string title, string? content)
    {
        if (string.IsNullOrWhiteSpace(content))
        {
            return;
        }

        col.Item().PaddingTop(10).Text(title).FontSize(14).Bold();
        col.Item().PaddingTop(4).Text(content);
    }
}
