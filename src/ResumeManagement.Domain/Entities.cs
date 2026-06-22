namespace ResumeManagement.Domain;

public abstract class Entity
{
    public long Id { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
    public DateTime? DeletedAt { get; set; }
}

public class SysUser : Entity
{
    public string Username { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string RealName { get; set; } = string.Empty;
    public string? Email { get; set; }
    public string? Phone { get; set; }
    public string? AvatarUrl { get; set; }
    public int Status { get; set; } = 1;
    public DateTime? LastLoginAt { get; set; }
    public string? LastLoginIp { get; set; }
    public int LoginFailCount { get; set; }
    public DateTime? LockedUntil { get; set; }
    public long? CreatedBy { get; set; }
    public List<SysUserRole> UserRoles { get; set; } = [];
}

public class SysRole : Entity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public int SortOrder { get; set; }
    public int Status { get; set; } = 1;
    public List<SysUserRole> UserRoles { get; set; } = [];
    public List<SysRolePermission> RolePermissions { get; set; } = [];
}

public class SysPermission : Entity
{
    public long ParentId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Type { get; set; } = "API";
    public string? Path { get; set; }
    public string? Method { get; set; }
    public int SortOrder { get; set; }
    public int Status { get; set; } = 1;
    public List<SysRolePermission> RolePermissions { get; set; } = [];
}

public class SysUserRole
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public SysUser? User { get; set; }
    public long RoleId { get; set; }
    public SysRole? Role { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class SysRolePermission
{
    public long Id { get; set; }
    public long RoleId { get; set; }
    public SysRole? Role { get; set; }
    public long PermissionId { get; set; }
    public SysPermission? Permission { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class Resume : Entity
{
    public long? OwnerUserId { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string Status { get; set; } = ResumeStatus.Draft;
    public long? AvatarFileId { get; set; }
    public FileAsset? AvatarFile { get; set; }
    public string? AvatarUrl { get; set; }
    public int Gender { get; set; }
    public DateOnly? BirthDate { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? City { get; set; }
    public string? JobIntention { get; set; }
    public decimal? WorkYears { get; set; }
    public string? Website { get; set; }
    public string? Summary { get; set; }
    public DateTime? PublishedAt { get; set; }
    public long? CreatedBy { get; set; }
    public long? UpdatedBy { get; set; }
    public List<ResumeEducation> Educations { get; set; } = [];
    public List<ResumeWork> Works { get; set; } = [];
    public List<ResumeProject> Projects { get; set; } = [];
    public List<ResumeSkill> Skills { get; set; } = [];
}

public class ResumeEducation : Entity
{
    public long ResumeId { get; set; }
    public string School { get; set; } = string.Empty;
    public string? Major { get; set; }
    public string? Degree { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? Description { get; set; }
    public int SortOrder { get; set; }
}

public class ResumeWork : Entity
{
    public long ResumeId { get; set; }
    public string Company { get; set; } = string.Empty;
    public string? Position { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? Description { get; set; }
    public int SortOrder { get; set; }
}

public class ResumeProject : Entity
{
    public long ResumeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Role { get; set; }
    public string? TechStack { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public string? Description { get; set; }
    public int SortOrder { get; set; }
    public List<ResumeProjectImage> Images { get; set; } = [];
}

public class ResumeProjectImage
{
    public long Id { get; set; }
    public long ProjectId { get; set; }
    public ResumeProject? Project { get; set; }
    public long FileId { get; set; }
    public FileAsset? File { get; set; }
    public string? Caption { get; set; }
    public int SortOrder { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? UpdatedAt { get; set; }
}

public class ResumeSkill : Entity
{
    public long ResumeId { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Level { get; set; } = 3;
    public int SortOrder { get; set; }
}

public class FileAsset : Entity
{
    public string StorageKey { get; set; } = string.Empty;
    public string OriginalName { get; set; } = string.Empty;
    public string ContentType { get; set; } = string.Empty;
    public long FileSize { get; set; }
    public string FileCategory { get; set; } = string.Empty;
    public string Url { get; set; } = string.Empty;
    public long? UploadedBy { get; set; }
}

public class ShareLink : Entity
{
    public long ResumeId { get; set; }
    public string TokenHash { get; set; } = string.Empty;
    public string? ShortCode { get; set; }
    public DateTime? ExpiresAt { get; set; }
    public int? MaxViews { get; set; }
    public int ViewCount { get; set; }
    public string Status { get; set; } = ShareLinkStatus.Active;
    public long? CreatedBy { get; set; }
    public DateTime? RevokedAt { get; set; }
    public long? RevokedBy { get; set; }
}

public class AccessLog
{
    public long Id { get; set; }
    public long? ShareLinkId { get; set; }
    public long ResumeId { get; set; }
    public DateTime AccessTime { get; set; } = DateTime.UtcNow;
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public string? Referer { get; set; }
    public string? Country { get; set; }
    public string? Region { get; set; }
    public string? City { get; set; }
    public string? RequestId { get; set; }
}

public class OperationLog
{
    public long Id { get; set; }
    public long? UserId { get; set; }
    public string? Username { get; set; }
    public string Module { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string? TargetType { get; set; }
    public long? TargetId { get; set; }
    public string? Description { get; set; }
    public string? RequestMethod { get; set; }
    public string? RequestUrl { get; set; }
    public string? RequestBody { get; set; }
    public int? ResponseCode { get; set; }
    public string? IpAddress { get; set; }
    public string? UserAgent { get; set; }
    public int? DurationMs { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class SysConfig
{
    public long Id { get; set; }
    public string ConfigKey { get; set; } = string.Empty;
    public string ConfigValue { get; set; } = string.Empty;
    public string? Description { get; set; }
    public long? UpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public static class ResumeStatus
{
    public const string Draft = "DRAFT";
    public const string Published = "PUBLISHED";
}

public static class ShareLinkStatus
{
    public const string Active = "ACTIVE";
    public const string Revoked = "REVOKED";
    public const string Expired = "EXPIRED";
}

public static class FileCategory
{
    public const string Avatar = "AVATAR";
    public const string ProjectImage = "PROJECT_IMAGE";
}
