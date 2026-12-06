using System.ComponentModel.DataAnnotations;
using API.Common;
using API.Profiles;
using Application.Mentors;
using Domain.Common;

namespace API.Mentors;

public sealed class MentorSearchRequest
{
    private const int MaxFilterIds = 20;

    [Range(PageResponse.MinLimit, PageResponse.MaxLimit)]
    public int Limit { get; init; } = PageResponse.DefaultLimit;

    public string? Cursor { get; init; }

    public Guid[] SkillIds { get; init; } = [];

    public Guid[] DirectionIds { get; init; } = [];

    public Guid[] ExperienceIds { get; init; } = [];

    public Guid? FormatId { get; init; }

    public bool? HasFreeTrial { get; init; }

    [RegularExpression(Money.Pattern)]
    public string? MinPrice { get; init; }

    [RegularExpression(Money.Pattern)]
    public string? MaxPrice { get; init; }

    public MentorSortBy SortBy { get; init; } = MentorSortBy.Price;

    public MentorSortDirection SortDirection { get; init; } = MentorSortDirection.Asc;

    public MentorSearchFilters ToFilters()
    {
        var minPrice = ParsePrice(MinPrice, nameof(MinPrice));
        var maxPrice = ParsePrice(MaxPrice, nameof(MaxPrice));
        if (minPrice > maxPrice)
        {
            throw new DomainException(nameof(MaxPrice), "Максимальная цена должна быть не ниже минимальной.");
        }

        return new(
            Require.Ids(SkillIds, 0, MaxFilterIds, nameof(SkillIds)).Order().ToArray(),
            Require.Ids(DirectionIds, 0, MaxFilterIds, nameof(DirectionIds)).Order().ToArray(),
            Require.Ids(ExperienceIds, 0, MaxFilterIds, nameof(ExperienceIds)).Order().ToArray(),
            FormatId is { } formatId ? Require.Id(formatId, nameof(FormatId)) : null,
            HasFreeTrial, minPrice, maxPrice, SortBy, SortDirection);
    }

    private static decimal? ParsePrice(string? value, string field)
    {
        try
        {
            return Money.Parse(value);
        }
        catch (FormatException)
        {
            throw new DomainException(field, "Укажите цену в рублях с двумя знаками после точки.");
        }
    }
}
