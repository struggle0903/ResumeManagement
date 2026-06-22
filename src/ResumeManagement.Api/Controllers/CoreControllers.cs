using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResumeManagement.Application;
using ResumeManagement.Domain;
using ResumeManagement.Infrastructure;

namespace ResumeManagement.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(AppDbContext db, IPasswordHasher passwordHasher, ITokenService tokenService) : ControllerBase
{
    [HttpPost("login")]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken cancellationToken)
    {
        var user = await db.Users
            .Include(x => x.UserRoles).ThenInclude(x => x.Role).ThenInclude(x => x!.RolePermissions).ThenInclude(x => x.Permission)
            .FirstOrDefaultAsync(x => x.Username == request.Username && x.DeletedAt == null, cancellationToken);

        if (user is null || user.Status != 1 || !passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            return Unauthorized(new { message = "账号或密码错误" });
        }

        user.LastLoginAt = DateTime.UtcNow;
        user.LastLoginIp = HttpContext.Connection.RemoteIpAddress?.ToString();
        user.LoginFailCount = 0;

        var roles = user.UserRoles.Select(x => x.Role!.Code).Distinct().ToArray();
        var permissions = user.UserRoles
            .SelectMany(x => x.Role!.RolePermissions.Select(rp => rp.Permission!.Code))
            .Distinct()
            .ToArray();

        await db.SaveChangesAsync(cancellationToken);
        return new LoginResponse(tokenService.CreateToken(user, roles, permissions), user.Username, user.RealName, roles, permissions);
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<ActionResult<object>> Me(CancellationToken cancellationToken)
    {
        var userId = this.CurrentUserId();
        var user = await db.Users
            .Include(x => x.UserRoles).ThenInclude(x => x.Role).ThenInclude(x => x!.RolePermissions).ThenInclude(x => x.Permission)
            .FirstOrDefaultAsync(x => x.Id == userId, cancellationToken);

        if (user is null)
        {
            return Unauthorized();
        }

        return new
        {
            user.Id,
            user.Username,
            user.RealName,
            Roles = user.UserRoles.Select(x => x.Role!.Code).Distinct(),
            Permissions = user.UserRoles.SelectMany(x => x.Role!.RolePermissions.Select(rp => rp.Permission!.Code)).Distinct()
        };
    }
}

[ApiController]
[Authorize]
[Route("api/users")]
public class UsersController(AppDbContext db, IPasswordHasher passwordHasher) : ControllerBase
{
    [HttpGet]
    [RequirePermission("system:user:list")]
    public async Task<object> List(string? keyword, CancellationToken cancellationToken)
    {
        var query = db.Users.Include(x => x.UserRoles).ThenInclude(x => x.Role).Where(x => x.DeletedAt == null);
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            query = query.Where(x => x.Username.Contains(keyword) || x.RealName.Contains(keyword));
        }

        return await query
            .OrderByDescending(x => x.Id)
            .Select(x => new
            {
                x.Id,
                x.Username,
                x.RealName,
                x.Email,
                x.Phone,
                x.Status,
                Roles = x.UserRoles.Select(r => r.Role!.Code)
            })
            .ToListAsync(cancellationToken);
    }

    [HttpPost]
    [RequirePermission("system:user:create")]
    public async Task<ActionResult<object>> Create(CreateUserRequest request, CancellationToken cancellationToken)
    {
        if (await db.Users.AnyAsync(x => x.Username == request.Username, cancellationToken))
        {
            return Conflict(new { message = "用户名已存在" });
        }

        var roles = await db.Roles.Where(x => request.RoleCodes.Contains(x.Code)).ToListAsync(cancellationToken);
        var user = new SysUser
        {
            Username = request.Username,
            RealName = request.RealName,
            Email = request.Email,
            Phone = request.Phone,
            PasswordHash = passwordHasher.Hash(request.Password),
            CreatedBy = this.CurrentUserId()
        };
        db.Users.Add(user);
        await db.SaveChangesAsync(cancellationToken);
        db.UserRoles.AddRange(roles.Select(x => new SysUserRole { UserId = user.Id, RoleId = x.Id }));
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(List), new { user.Id }, new { user.Id });
    }

    [HttpPut("{id:long}/roles")]
    [RequirePermission("system:user:update")]
    public async Task<IActionResult> AssignRoles(long id, UserRoleAssignRequest request, CancellationToken cancellationToken)
    {
        var existing = db.UserRoles.Where(x => x.UserId == id);
        db.UserRoles.RemoveRange(existing);
        var roleIds = await db.Roles.Where(x => request.RoleCodes.Contains(x.Code)).Select(x => x.Id).ToListAsync(cancellationToken);
        db.UserRoles.AddRange(roleIds.Select(roleId => new SysUserRole { UserId = id, RoleId = roleId }));
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Authorize]
[Route("api/roles")]
public class RolesController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [RequirePermission("system:role:list")]
    public Task<List<SysRole>> List(CancellationToken cancellationToken)
    {
        return db.Roles.Where(x => x.DeletedAt == null).OrderBy(x => x.SortOrder).ToListAsync(cancellationToken);
    }

    [HttpPost]
    [RequirePermission("system:role:create")]
    public async Task<ActionResult<SysRole>> Create(SysRole role, CancellationToken cancellationToken)
    {
        db.Roles.Add(role);
        await db.SaveChangesAsync(cancellationToken);
        return role;
    }

    [HttpPut("{id:long}/permissions")]
    [RequirePermission("system:role:assign-permission")]
    public async Task<IActionResult> AssignPermissions(long id, RoleAssignRequest request, CancellationToken cancellationToken)
    {
        db.RolePermissions.RemoveRange(db.RolePermissions.Where(x => x.RoleId == id));
        var permissionIds = await db.Permissions.Where(x => request.PermissionCodes.Contains(x.Code)).Select(x => x.Id).ToListAsync(cancellationToken);
        db.RolePermissions.AddRange(permissionIds.Select(permissionId => new SysRolePermission { RoleId = id, PermissionId = permissionId }));
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }
}

[ApiController]
[Authorize]
[Route("api/permissions")]
public class PermissionsController(AppDbContext db) : ControllerBase
{
    [HttpGet("tree")]
    [RequirePermission("system:permission:list")]
    public Task<List<SysPermission>> Tree(CancellationToken cancellationToken)
    {
        return db.Permissions.OrderBy(x => x.SortOrder).ToListAsync(cancellationToken);
    }
}

[ApiController]
[Authorize]
[Route("api/resumes")]
public class ResumesController(AppDbContext db, IFileStorage fileStorage, IResumePdfService pdfService) : ControllerBase
{
    [HttpGet]
    [RequirePermission("resume:list")]
    public async Task<object> List(CancellationToken cancellationToken)
    {
        return await db.Resumes
            .Where(x => x.DeletedAt == null)
            .OrderByDescending(x => x.Id)
            .Select(x => new { x.Id, x.DisplayName, x.Title, x.Status, x.AvatarUrl, x.PublishedAt, x.CreatedAt })
            .ToListAsync(cancellationToken);
    }

    [HttpGet("{id:long}")]
    [RequirePermission("resume:list")]
    public async Task<ActionResult<Resume>> Get(long id, CancellationToken cancellationToken)
    {
        var resume = await FullResumeQuery().FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null, cancellationToken);
        return resume is null ? NotFound() : resume;
    }

    [HttpPost]
    [RequirePermission("resume:create")]
    public async Task<ActionResult<Resume>> Create(ResumeUpsertRequest request, CancellationToken cancellationToken)
    {
        var resume = new Resume { CreatedBy = this.CurrentUserId() };
        ApplyResume(resume, request);
        db.Resumes.Add(resume);
        await db.SaveChangesAsync(cancellationToken);
        return CreatedAtAction(nameof(Get), new { id = resume.Id }, resume);
    }

    [HttpPut("{id:long}")]
    [RequirePermission("resume:update")]
    public async Task<IActionResult> Update(long id, ResumeUpsertRequest request, CancellationToken cancellationToken)
    {
        var resume = await FullResumeQuery().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (resume is null)
        {
            return NotFound();
        }

        db.ResumeEducations.RemoveRange(resume.Educations);
        db.ResumeWorks.RemoveRange(resume.Works);
        db.ResumeProjects.RemoveRange(resume.Projects);
        db.ResumeSkills.RemoveRange(resume.Skills);
        ApplyResume(resume, request);
        resume.UpdatedBy = this.CurrentUserId();
        resume.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpDelete("{id:long}")]
    [RequirePermission("resume:delete")]
    public async Task<IActionResult> Delete(long id, CancellationToken cancellationToken)
    {
        var resume = await db.Resumes.FindAsync([id], cancellationToken);
        if (resume is null)
        {
            return NotFound();
        }

        resume.DeletedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:long}/publish")]
    [RequirePermission("resume:publish")]
    public async Task<IActionResult> Publish(long id, CancellationToken cancellationToken)
    {
        var resume = await db.Resumes.FindAsync([id], cancellationToken);
        if (resume is null)
        {
            return NotFound();
        }

        resume.Status = ResumeStatus.Published;
        resume.PublishedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{id:long}/avatar")]
    [RequirePermission("resume:update")]
    public async Task<ActionResult<FileAsset>> UploadAvatar(long id, IFormFile file, CancellationToken cancellationToken)
    {
        var resume = await db.Resumes.FindAsync([id], cancellationToken);
        if (resume is null)
        {
            return NotFound();
        }

        var validation = ValidateImage(file, 2 * 1024 * 1024);
        if (validation is not null)
        {
            return BadRequest(new { message = validation });
        }

        await using var stream = file.OpenReadStream();
        var asset = await fileStorage.SaveAsync(stream, file.FileName, file.ContentType, FileCategory.Avatar, this.CurrentUserId(), cancellationToken);
        db.FileAssets.Add(asset);
        await db.SaveChangesAsync(cancellationToken);
        resume.AvatarFileId = asset.Id;
        resume.AvatarUrl = asset.Url;
        await db.SaveChangesAsync(cancellationToken);
        return asset;
    }

    [HttpGet("{id:long}/export-pdf")]
    [RequirePermission("resume:export-pdf")]
    public async Task<IActionResult> ExportPdf(long id, CancellationToken cancellationToken)
    {
        var resume = await FullResumeQuery()
            .Include(x => x.AvatarFile)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (resume is null)
        {
            return NotFound();
        }

        var bytes = await pdfService.GenerateAsync(resume, cancellationToken);
        var fileName = $"{resume.DisplayName}-简历-{DateTime.Now:yyyyMMdd}.pdf";
        return File(bytes, "application/pdf", fileName);
    }

    [HttpPost("{resumeId:long}/projects")]
    [RequirePermission("resume:project:create")]
    public async Task<ActionResult<ResumeProject>> CreateProject(long resumeId, CreateProjectRequest request, CancellationToken cancellationToken)
    {
        if (!await db.Resumes.AnyAsync(x => x.Id == resumeId, cancellationToken))
        {
            return NotFound();
        }

        var project = new ResumeProject
        {
            ResumeId = resumeId,
            Name = request.Name,
            Role = request.Role,
            TechStack = request.TechStack,
            StartDate = request.StartDate,
            EndDate = request.EndDate,
            Description = request.Description,
            SortOrder = request.SortOrder
        };
        db.ResumeProjects.Add(project);
        await db.SaveChangesAsync(cancellationToken);
        return project;
    }

    [HttpPost("{resumeId:long}/projects/{projectId:long}/images")]
    [RequirePermission("file:upload")]
    public async Task<ActionResult<object>> UploadProjectImages(long resumeId, long projectId, List<IFormFile> files, CancellationToken cancellationToken)
    {
        var project = await db.ResumeProjects.FirstOrDefaultAsync(x => x.Id == projectId && x.ResumeId == resumeId, cancellationToken);
        if (project is null)
        {
            return NotFound();
        }

        var created = new List<FileAsset>();
        foreach (var file in files)
        {
            var validation = ValidateImage(file, 5 * 1024 * 1024);
            if (validation is not null)
            {
                return BadRequest(new { message = validation });
            }

            await using var stream = file.OpenReadStream();
            var asset = await fileStorage.SaveAsync(stream, file.FileName, file.ContentType, FileCategory.ProjectImage, this.CurrentUserId(), cancellationToken);
            db.FileAssets.Add(asset);
            await db.SaveChangesAsync(cancellationToken);
            db.ResumeProjectImages.Add(new ResumeProjectImage { ProjectId = project.Id, FileId = asset.Id, SortOrder = created.Count });
            created.Add(asset);
        }

        await db.SaveChangesAsync(cancellationToken);
        return new { files = created };
    }

    [HttpPut("/api/projects/{projectId:long}/images/order")]
    [RequirePermission("resume:project:update")]
    public async Task<IActionResult> SortProjectImages(long projectId, ProjectImageOrderRequest request, CancellationToken cancellationToken)
    {
        var images = await db.ResumeProjectImages.Where(x => x.ProjectId == projectId).ToListAsync(cancellationToken);
        foreach (var item in request.Items)
        {
            var image = images.FirstOrDefault(x => x.Id == item.ImageId);
            if (image is null)
            {
                continue;
            }

            image.SortOrder = item.SortOrder;
            image.Caption = item.Caption;
            image.UpdatedAt = DateTime.UtcNow;
        }

        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    private IQueryable<Resume> FullResumeQuery()
    {
        return db.Resumes
            .Include(x => x.Educations)
            .Include(x => x.Works)
            .Include(x => x.Projects).ThenInclude(x => x.Images).ThenInclude(x => x.File)
            .Include(x => x.Skills);
    }

    private static void ApplyResume(Resume resume, ResumeUpsertRequest request)
    {
        resume.DisplayName = request.DisplayName;
        resume.Title = request.Title;
        resume.OwnerUserId = request.OwnerUserId;
        resume.Gender = request.Gender;
        resume.BirthDate = request.BirthDate;
        resume.Phone = request.Phone;
        resume.Email = request.Email;
        resume.City = request.City;
        resume.JobIntention = request.JobIntention;
        resume.WorkYears = request.WorkYears;
        resume.Website = request.Website;
        resume.Summary = request.Summary;
        resume.Educations = request.Educations?.Select(x => new ResumeEducation { School = x.School, Major = x.Major, Degree = x.Degree, StartDate = x.StartDate, EndDate = x.EndDate, Description = x.Description, SortOrder = x.SortOrder }).ToList() ?? [];
        resume.Works = request.Works?.Select(x => new ResumeWork { Company = x.Company, Position = x.Position, StartDate = x.StartDate, EndDate = x.EndDate, Description = x.Description, SortOrder = x.SortOrder }).ToList() ?? [];
        resume.Projects = request.Projects?.Select(x => new ResumeProject { Name = x.Name, Role = x.Role, TechStack = x.TechStack, StartDate = x.StartDate, EndDate = x.EndDate, Description = x.Description, SortOrder = x.SortOrder }).ToList() ?? [];
        resume.Skills = request.Skills?.Select(x => new ResumeSkill { Name = x.Name, Level = x.Level, SortOrder = x.SortOrder }).ToList() ?? [];
    }

    private static string? ValidateImage(IFormFile file, long maxBytes)
    {
        var allowed = new[] { "image/jpeg", "image/png", "image/webp" };
        if (file.Length <= 0 || file.Length > maxBytes)
        {
            return "文件大小不符合要求";
        }

        return allowed.Contains(file.ContentType) ? null : "仅支持 jpg/png/webp 图片";
    }
}

[ApiController]
[Authorize]
[Route("api/resumes/{resumeId:long}/share-links")]
public class ShareLinksController(AppDbContext db) : ControllerBase
{
    [HttpGet]
    [RequirePermission("share:link:list")]
    public Task<List<ShareLink>> List(long resumeId, CancellationToken cancellationToken)
    {
        return db.ShareLinks.Where(x => x.ResumeId == resumeId && x.DeletedAt == null).OrderByDescending(x => x.Id).ToListAsync(cancellationToken);
    }

    [HttpPost]
    [RequirePermission("share:link:create")]
    public async Task<ActionResult<object>> Create(long resumeId, CreateShareLinkRequest request, CancellationToken cancellationToken)
    {
        if (!await db.Resumes.AnyAsync(x => x.Id == resumeId && x.Status == ResumeStatus.Published, cancellationToken))
        {
            return BadRequest(new { message = "仅已发布简历可创建分享链接" });
        }

        var token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).Replace("+", "-").Replace("/", "_").TrimEnd('=');
        var link = new ShareLink
        {
            ResumeId = resumeId,
            TokenHash = HashToken(token),
            ShortCode = RandomNumberGenerator.GetHexString(6).ToLowerInvariant(),
            ExpiresAt = request.ExpiresAt,
            MaxViews = request.MaxViews,
            CreatedBy = this.CurrentUserId()
        };
        db.ShareLinks.Add(link);
        await db.SaveChangesAsync(cancellationToken);
        return new { link.Id, token, url = $"/r/{resumeId}?token={token}", shortUrl = $"/s/{link.ShortCode}" };
    }

    [HttpPost("/api/share-links/{id:long}/revoke")]
    [RequirePermission("share:link:revoke")]
    public async Task<IActionResult> Revoke(long id, CancellationToken cancellationToken)
    {
        var link = await db.ShareLinks.FindAsync([id], cancellationToken);
        if (link is null)
        {
            return NotFound();
        }

        link.Status = ShareLinkStatus.Revoked;
        link.RevokedAt = DateTime.UtcNow;
        link.RevokedBy = this.CurrentUserId();
        await db.SaveChangesAsync(cancellationToken);
        return NoContent();
    }

    public static string HashToken(string token)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();
    }
}

[ApiController]
[Route("api/public/resumes")]
public class PublicResumesController(AppDbContext db) : ControllerBase
{
    [HttpGet("{id:long}")]
    public async Task<ActionResult<Resume>> Get(long id, string token, CancellationToken cancellationToken)
    {
        var tokenHash = ShareLinksController.HashToken(token);
        var link = await db.ShareLinks.FirstOrDefaultAsync(x => x.ResumeId == id && x.TokenHash == tokenHash, cancellationToken);
        if (link is null || link.Status != ShareLinkStatus.Active || link.ExpiresAt < DateTime.UtcNow || (link.MaxViews is not null && link.ViewCount >= link.MaxViews))
        {
            return Forbid();
        }

        var resume = await db.Resumes
            .Include(x => x.Educations)
            .Include(x => x.Works)
            .Include(x => x.Projects).ThenInclude(x => x.Images).ThenInclude(x => x.File)
            .Include(x => x.Skills)
            .FirstOrDefaultAsync(x => x.Id == id && x.Status == ResumeStatus.Published && x.DeletedAt == null, cancellationToken);
        if (resume is null)
        {
            return NotFound();
        }

        link.ViewCount++;
        db.AccessLogs.Add(new AccessLog
        {
            ShareLinkId = link.Id,
            ResumeId = id,
            IpAddress = HttpContext.Connection.RemoteIpAddress?.ToString(),
            UserAgent = Request.Headers.UserAgent.ToString(),
            Referer = Request.Headers.Referer.ToString(),
            RequestId = HttpContext.TraceIdentifier
        });
        await db.SaveChangesAsync(cancellationToken);
        return resume;
    }
}

[ApiController]
[Authorize]
[Route("api/files")]
public class FilesController(AppDbContext db, IFileStorage fileStorage) : ControllerBase
{
    [HttpGet("{id:long}")]
    public async Task<IActionResult> Get(long id, CancellationToken cancellationToken)
    {
        var file = await db.FileAssets.FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null, cancellationToken);
        if (file is null)
        {
            return NotFound();
        }

        var stream = await fileStorage.OpenReadAsync(file, cancellationToken);
        return File(stream, file.ContentType, file.OriginalName);
    }

    [AllowAnonymous]
    [HttpGet("by-key/{*key}")]
    public async Task<IActionResult> GetByKey(string key, CancellationToken cancellationToken)
    {
        key = Uri.UnescapeDataString(key);
        var file = await db.FileAssets.FirstOrDefaultAsync(x => x.StorageKey == key && x.DeletedAt == null, cancellationToken);
        if (file is null)
        {
            return NotFound();
        }

        var stream = await fileStorage.OpenReadAsync(file, cancellationToken);
        return File(stream, file.ContentType);
    }
}

[ApiController]
[Authorize]
[Route("api/audit")]
public class AuditController(AppDbContext db) : ControllerBase
{
    [HttpGet("operations")]
    [RequirePermission("audit:operation:view")]
    public Task<List<OperationLog>> Operations(CancellationToken cancellationToken)
    {
        return db.OperationLogs.OrderByDescending(x => x.Id).Take(200).ToListAsync(cancellationToken);
    }

    [HttpGet("access")]
    [RequirePermission("audit:access:view")]
    public Task<List<AccessLog>> Access(CancellationToken cancellationToken)
    {
        return db.AccessLogs.OrderByDescending(x => x.Id).Take(200).ToListAsync(cancellationToken);
    }
}
