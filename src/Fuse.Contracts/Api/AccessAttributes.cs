namespace Fuse.Contracts.Api;

/// <summary>
/// Who may send a request. Every contract must carry exactly one of these; the host refuses
/// to start otherwise. Enforced on the HTTP endpoint and again in the in-process pipeline.
/// </summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public abstract class AccessAttribute : Attribute;

/// <summary>Anyone, signed in or not.</summary>
public sealed class PublicAttribute : AccessAttribute;

/// <summary>Any signed-in user, including public-site guests. The handler must scope data to the caller.</summary>
public sealed class AuthenticatedAttribute : AccessAttribute;

/// <summary>Any back-office user (a staff role), with no specific permission.</summary>
public sealed class StaffAttribute : AccessAttribute;

/// <summary>A staff user holding a specific permission.</summary>
public sealed class PermissionAttribute(string action, string resource) : AccessAttribute
{
    public string Action { get; } = action;
    public string Resource { get; } = resource;
    public string Name => FusePermission.NameFor(Action, Resource);

    /// <summary>
    /// Another action on the same resource that also allows the request: uploads used by both the create and the
    /// edit wizard take Create or Update, as legacy (whose create dialogs uploaded too).
    /// </summary>
    public string? OrAction { get; set; }

    /// <summary>The permission this request needs: an <see cref="ICreateOrUpdate"/> creating a record needs Create, not Update.</summary>
    public string NameFor(object? request) =>
        request is ICreateOrUpdate { Creates: true } && Action == FuseAction.Update ? FusePermission.NameFor(FuseAction.Create, Resource) : Name;
}

/// <summary>
/// A save that creates a record when it has no id yet. Its <see cref="PermissionAttribute"/> names Update; creating
/// needs Create instead, as legacy (separate Create and Edit buttons), so staff who may only add records can.
/// Implement it explicitly so it isn't serialised.
/// </summary>
public interface ICreateOrUpdate
{
    bool Creates { get; }
}
