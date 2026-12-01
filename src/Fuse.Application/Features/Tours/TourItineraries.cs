using Fuse.Shared.Text;
using Fuse.Application.Common.Files;
using Fuse.Contracts.Tours;
using Fuse.Domain.Catalog.Tours;

namespace Fuse.Application.Features.Tours;

/// <summary>
/// A tour's itineraries for the tour editor, and saving the editor's wanted list: itineraries and their sections in the
/// given order (SortOrder), anything left out removed, new photos attached from uploads. Section photos have no order
/// column, so they keep the order they were added in.
/// </summary>
internal sealed class TourItineraries(IAppDbContext db, IFileStore files, DefaultIdType tourId, bool isNew)
{
    public static async Task<IReadOnlyList<TourItineraryEdit>> LoadAsync(IAppDbContext db, DefaultIdType tourId, CancellationToken cancellationToken)
    {
        var itineraries = await db.TourItineraries.AsNoTracking().Where(i => i.TourId == tourId)
            .OrderBy(i => i.SortOrder).ThenBy(i => i.CreatedOn).ToListAsync(cancellationToken);
        if (itineraries.Count == 0)
            return [];
        var itineraryIds = itineraries.Select(i => i.Id).ToList();
        var sections = await db.TourItinerarySections.AsNoTracking().Where(s => itineraryIds.Contains(s.TourItineraryId))
            .OrderBy(s => s.SortOrder).ThenBy(s => s.CreatedOn).ToListAsync(cancellationToken);
        var sectionIds = sections.Select(s => s.Id).ToList();
        var images = await db.TourItinerarySectionImages.AsNoTracking().Where(i => sectionIds.Contains(i.TourItinerarySectionId))
            .OrderBy(i => i.CreatedOn).ThenBy(i => i.Id)
            .Select(i => new { i.Id, i.TourItinerarySectionId, i.ThumbnailImagePath })
            .ToListAsync(cancellationToken);

        return
        [
            .. itineraries.Select(i => new TourItineraryEdit
            {
                Id = i.Id,
                Header = i.Header,
                Title = i.Title,
                Description = i.Description,
                Sections =
                [
                    .. sections.Where(s => s.TourItineraryId == i.Id).Select(s => new TourItinerarySectionEdit
                    {
                        Id = s.Id,
                        Title = s.Title ?? "",
                        SubTitle = s.SubTitle,
                        Description = s.Description,
                        Highlights = s.Highlights,
                        Images = [.. images.Where(m => m.TourItinerarySectionId == s.Id).Select(m => new TourItineraryImage(m.Id, m.ThumbnailImagePath))],
                    }),
                ],
            }),
        ];
    }

    public async Task ApplyAsync(List<TourItineraryEdit> wanted, CancellationToken cancellationToken)
    {
        var itineraries = isNew ? [] : await db.TourItineraries.Where(i => i.TourId == tourId).ToListAsync(cancellationToken);
        var itineraryIds = itineraries.Select(i => i.Id).ToList();
        var sections = itineraryIds.Count == 0 ? []
            : await db.TourItinerarySections.Where(s => itineraryIds.Contains(s.TourItineraryId)).ToListAsync(cancellationToken);
        var sectionIds = sections.Select(s => s.Id).ToList();
        var images = sectionIds.Count == 0 ? []
            : await db.TourItinerarySectionImages.Where(i => sectionIds.Contains(i.TourItinerarySectionId)).ToListAsync(cancellationToken);

        var keptItineraries = new HashSet<DefaultIdType>();
        var keptSections = new HashSet<DefaultIdType>();
        var keptImages = new HashSet<DefaultIdType>();

        for (var index = 0; index < wanted.Count; index++)
        {
            var edit = wanted[index];
            var itinerary = edit.Id is { } id
                ? itineraries.FirstOrDefault(i => i.Id == id) ?? throw Gone()
                : Added(db.TourItineraries, new TourItinerary { TourId = tourId });
            itinerary.Header = edit.Header.Trim();
            itinerary.Title = Text(edit.Title);
            itinerary.Description = Rich(edit.Description);
            itinerary.SortOrder = index;
            keptItineraries.Add(itinerary.Id);

            for (var position = 0; position < edit.Sections.Count; position++)
            {
                var sectionEdit = edit.Sections[position];
                var section = sectionEdit.Id is { } sectionId
                    ? sections.FirstOrDefault(s => s.Id == sectionId) ?? throw Gone()
                    : Added(db.TourItinerarySections, new TourItinerarySection());
                section.TourItineraryId = itinerary.Id;
                section.Title = sectionEdit.Title.Trim();
                section.SubTitle = Text(sectionEdit.SubTitle);
                section.Description = Rich(sectionEdit.Description);
                section.Highlights = Rich(sectionEdit.Highlights);
                section.SortOrder = position;
                keptSections.Add(section.Id);

                foreach (var image in sectionEdit.Images)
                {
                    if (image.Id is { } imageId)
                    {
                        if (images.FirstOrDefault(i => i.Id == imageId && i.TourItinerarySectionId == section.Id) is null)
                            throw Gone();
                        keptImages.Add(imageId);
                    }
                    else if (files.IsTenantFile(image.Url, FileKind.Image))
                    {
                        db.TourItinerarySectionImages.Add(TourItinerarySectionImage.Create(section.Id, image.Url));
                    }
                    else
                    {
                        throw new RequestValidationException("Itineraries", "An itinerary photo wasn't uploaded here. Add it again.");
                    }
                }
            }
        }

        db.TourItinerarySectionImages.RemoveRange(images.Where(i => !keptImages.Contains(i.Id)));
        db.TourItinerarySections.RemoveRange(sections.Where(s => !keptSections.Contains(s.Id)));
        db.TourItineraries.RemoveRange(itineraries.Where(i => !keptItineraries.Contains(i.Id)));
    }

    private static T Added<T>(DbSet<T> set, T entity) where T : class
    {
        set.Add(entity);
        return entity;
    }

    private static BusinessRuleException Gone() =>
        new("Part of an itinerary was changed or removed by someone else. Reopen the tour and try again.");

    private static string? Text(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static string? Rich(string? html) => string.IsNullOrWhiteSpace(html) ? null : html.NormalizeRichText();
}
