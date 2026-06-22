using ResumeManagement.Domain;

namespace ResumeManagement.Application;

public record LoginRequest(string Username, string Password);
public record LoginResponse(string AccessToken, string Username, string RealName, string[] Roles, string[] Permissions);

public record ResumeUpsertRequest(
    string DisplayName,
    string Title,
    long? OwnerUserId,
    int Gender,
    DateOnly? BirthDate,
    string? Phone,
    string? Email,
    string? City,
    string? JobIntention,
    decimal? WorkYears,
    string? Website,
    string? Summary,
    List<ResumeEducationDto>? Educations,
    List<ResumeWorkDto>? Works,
    List<ResumeProjectDto>? Projects,
    List<ResumeSkillDto>? Skills);

public record ResumeEducationDto(long? Id, string School, string? Major, string? Degree, DateOnly? StartDate, DateOnly? EndDate, string? Description, int SortOrder);
public record ResumeWorkDto(long? Id, string Company, string? Position, DateOnly? StartDate, DateOnly? EndDate, string? Description, int SortOrder);
public record ResumeProjectDto(long? Id, string Name, string? Role, string? TechStack, DateOnly? StartDate, DateOnly? EndDate, string? Description, int SortOrder);
public record ResumeSkillDto(long? Id, string Name, int Level, int SortOrder);
public record CreateProjectRequest(string Name, string? Role, string? TechStack, DateOnly? StartDate, DateOnly? EndDate, string? Description, int SortOrder);
public record CreateShareLinkRequest(DateTime? ExpiresAt, int? MaxViews);
public record CreateUserRequest(string Username, string Password, string RealName, string? Email, string? Phone, string[] RoleCodes);
public record RoleAssignRequest(string[] PermissionCodes);
public record UserRoleAssignRequest(string[] RoleCodes);
public record ProjectImageOrderRequest(List<ProjectImageOrderItem> Items);
public record ProjectImageOrderItem(long ImageId, int SortOrder, string? Caption);

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string passwordHash);
}

public interface ITokenService
{
    string CreateToken(SysUser user, IReadOnlyCollection<string> roles, IReadOnlyCollection<string> permissions);
}

public interface IFileStorage
{
    Task<FileAsset> SaveAsync(Stream stream, string originalName, string contentType, string category, long? uploadedBy, CancellationToken cancellationToken);
    Task<Stream> OpenReadAsync(FileAsset file, CancellationToken cancellationToken);
    Task DeleteAsync(FileAsset file, CancellationToken cancellationToken);
}

public interface IResumePdfService
{
    Task<byte[]> GenerateAsync(Resume resume, CancellationToken cancellationToken);
}
