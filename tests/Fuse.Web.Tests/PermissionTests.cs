using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Shouldly;
using Fuse.Contracts.Api;
using Fuse.Contracts.Bookings;
using Fuse.Contracts.Common;
using Fuse.Contracts.Galleries;
using Fuse.Contracts.Identity;
using Fuse.Contracts.Pages;
using Fuse.Domain.Identity;
using Fuse.Shared.Authorization;
using Fuse.Shared.Text;

namespace Fuse.Web.Tests;

/// <summary>Permissions behave as on legacy: Create alone adds records, View alone loads the Pages list, Guest isn't a staff role.</summary>
public sealed class PermissionTests(TestApp app)
{
    private CancellationToken Ct => TestContext.Current.CancellationToken;
    private static readonly FileUpload Png = new("image.png", "image/png", [0x89, 0x50, 0x4E, 0x47, 1, 2, 3]);

    /// <summary>
    /// A member of staff with only <paramref name="permissions"/>: a role of their own, plus Supplier so they count as
    /// staff (Supplier itself only gives View Calendar).
    /// </summary>
    private async Task<IApi> StaffWithAsync(params string[] permissions)
    {
        var admin = await app.AdminApiAsync();
        var roleId = await admin.Send(new CreateRole($"Test role {Guid.NewGuid():N}", null), Ct);
        await admin.Send(new UpdateRolePermissions(roleId, permissions), Ct);
        var supplierRoleId = (await admin.Send(new ListRoles(), Ct)).Single(r => r.Name == FuseRoles.Supplier).Id;

        var email = $"perm-{Guid.NewGuid():N}@tests.invalid";
        var id = await admin.Send(new CreateStaff(new UserProfile { FirstName = "Perm", LastName = "Tester", Email = email }, TestApp.Password, TestApp.Password), Ct);
        await admin.Send(new UpdateUserRoles(id, [roleId, supplierRoleId]), Ct);
        return new Fuse.Web.Client.Api.HttpApi(await app.SignedInAsync(email, staffOnly: true));
    }

    [Fact]
    public async Task Create_alone_adds_a_record_but_doesnt_change_one()
    {
        var api = await StaffWithAsync(FusePermission.NameFor(FuseAction.View, FuseResource.Seo), FusePermission.NameFor(FuseAction.Create, FuseResource.Seo));

        var from = $"/perm-{Guid.NewGuid():N}";
        var id = await api.Send(new SavePageRedirect(null, from, "/new-page"), Ct);
        await Should.ThrowAsync<ForbiddenException>(() => api.Send(new SavePageRedirect(id, from, "/newer-page"), Ct).AsTask());
    }

    [Fact]
    public async Task Update_alone_changes_a_record_but_doesnt_add_one()
    {
        var from = $"/perm-{Guid.NewGuid():N}";
        var id = await (await app.AdminApiAsync()).Send(new SavePageRedirect(null, from, "/new-page"), Ct);
        var api = await StaffWithAsync(FusePermission.NameFor(FuseAction.View, FuseResource.Seo), FusePermission.NameFor(FuseAction.Update, FuseResource.Seo));

        await api.Send(new SavePageRedirect(id, from, "/newer-page"), Ct);
        await Should.ThrowAsync<ForbiddenException>(() => api.Send(new SavePageRedirect(null, $"/perm-{Guid.NewGuid():N}", "/x"), Ct).AsTask());
    }

    [Fact]
    public async Task Create_alone_uploads_pictures_for_a_new_record()
    {
        var api = await StaffWithAsync(FusePermission.NameFor(FuseAction.View, FuseResource.Gallery), FusePermission.NameFor(FuseAction.Create, FuseResource.Gallery));
        (await api.Send(new UploadGalleryImage(Png), Ct)).ShouldEndWith(".png");

        var none = await StaffWithAsync(FusePermission.NameFor(FuseAction.View, FuseResource.Gallery));
        await Should.ThrowAsync<ForbiddenException>(() => none.Send(new UploadGalleryImage(Png), Ct).AsTask());
    }

    [Fact]
    public void A_new_booking_needs_create_bookings_and_a_change_update_bookings()
    {
        var permission = (PermissionAttribute)Contracts.Named(nameof(SaveBooking)).Access!;
        permission.NameFor(new SaveBooking(new BookingEditor())).ShouldBe(FusePermission.NameFor(FuseAction.Create, FuseResource.Bookings));
        permission.NameFor(new SaveBooking(new BookingEditor { Id = Guid.NewGuid() })).ShouldBe(FusePermission.NameFor(FuseAction.Update, FuseResource.Bookings));
    }

    public static TheoryData<string> SavesWithAnId => Contracts.Names(c =>
        c.Access is PermissionAttribute { Action: FuseAction.Update } && c.Type.GetProperty("Id")?.PropertyType == typeof(DefaultIdType?));

    [Theory, MemberData(nameof(SavesWithAnId))]
    public void Saves_that_create_without_an_id_take_the_create_permission(string name) =>
        typeof(ICreateOrUpdate).IsAssignableFrom(Contracts.Named(name).Type).ShouldBeTrue($"{name} creates when it has no Id: implement ICreateOrUpdate.");

    [Fact]
    public async Task View_pages_alone_loads_the_pages_list()
    {
        var api = await StaffWithAsync(FusePermission.NameFor(FuseAction.View, FuseResource.Pages));
        await api.Send(new SearchPages(), Ct);
    }

    [Fact]
    public async Task Manage_roles_doesnt_offer_guest_and_saving_keeps_it()
    {
        var admin = await app.AdminApiAsync();
        var email = $"perm-{Guid.NewGuid():N}@tests.invalid";
        var id = await admin.Send(new CreateStaff(new UserProfile { FirstName = "Also", LastName = "Customer", Email = email }, TestApp.Password, TestApp.Password), Ct);
        await using (var scope = TestBookings.TenantScope(app))
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            (await users.AddToRoleAsync((await users.FindByIdAsync(id))!, FuseRoles.Guest)).Succeeded.ShouldBeTrue();
        }

        var roles = await admin.Send(new GetUserRoles(id), Ct);
        roles.ShouldNotContain(r => r.RoleName == FuseRoles.Guest);
        await admin.Send(new UpdateUserRoles(id, [.. roles.Where(r => r.Assigned).Select(r => r.RoleId)]), Ct);

        await using (var scope = TestBookings.TenantScope(app))
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
            (await users.IsInRoleAsync((await users.FindByIdAsync(id))!, FuseRoles.Guest)).ShouldBeTrue();
        }
    }

    [Theory]
    [InlineData("<p>Three <strong>tours</strong>,&nbsp;one&amp;price</p>\n<p>Book now</p>", "Three tours, one&price Book now")]
    [InlineData("<p><br></p>", "")]
    [InlineData(null, "")]
    public void Package_descriptions_show_as_plain_text(string? html, string text) =>
        html.ToPlainText().ShouldBe(text);
}
