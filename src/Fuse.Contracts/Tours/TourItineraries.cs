namespace Fuse.Contracts.Tours;

/// <summary>
/// One of a tour's itineraries in the tour editor (e.g. "3 Days"): its header, title, introduction and sections in order.
/// <see cref="Id"/> is null for one added in the editor.
/// </summary>
public sealed record TourItineraryEdit
{
    public DefaultIdType? Id { get; init; }
    public string Header { get; set; } = "";
    public string? Title { get; set; }
    /// <summary>The introduction (rich text).</summary>
    public string? Description { get; set; }
    public List<TourItinerarySectionEdit> Sections { get; init; } = [];
}

/// <summary>A section of an itinerary (e.g. "Day 1"), with its photos in order.</summary>
public sealed record TourItinerarySectionEdit
{
    public DefaultIdType? Id { get; init; }
    public string Title { get; set; } = "";
    public string? SubTitle { get; set; }
    /// <summary>Rich text.</summary>
    public string? Description { get; set; }
    /// <summary>Rich text.</summary>
    public string? Highlights { get; set; }
    public List<TourItineraryImage> Images { get; init; } = [];
}

/// <summary>A section photo: a saved one (<see cref="Id"/>; <see cref="Url"/> is its thumbnail) or a new upload
/// (<see cref="Url"/> from <see cref="UploadTourImage"/>, attached on Save).</summary>
public sealed record TourItineraryImage(DefaultIdType? Id, string Url);

public sealed class TourItineraryEditValidator : AbstractValidator<TourItineraryEdit>
{
    public TourItineraryEditValidator()
    {
        RuleFor(x => x.Header).NotEmpty().MaximumLength(100);
        RuleFor(x => x.Title).MaximumLength(200);
        RuleForEach(x => x.Sections).SetValidator(new TourItinerarySectionEditValidator());
    }
}

public sealed class TourItinerarySectionEditValidator : AbstractValidator<TourItinerarySectionEdit>
{
    public TourItinerarySectionEditValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(300).WithName("Section title");
        RuleFor(x => x.SubTitle).MaximumLength(300).WithName("Section subtitle");
    }
}
