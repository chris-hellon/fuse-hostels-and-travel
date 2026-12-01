using Fuse.Contracts.Site;

namespace Fuse.Site.Components.Stay;

/// <summary>The rooms pop-up's hostel and dates (StayAddCard asks, the page shows StayRoomsModal).</summary>
public sealed record StayRoomsRequest(SiteStayHostel Hostel, DateOnly CheckIn, DateOnly CheckOut);
