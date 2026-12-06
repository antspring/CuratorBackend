using System.ComponentModel.DataAnnotations;
using API.Common;

namespace API.Mentors;

public sealed class MentorSearchRequest
{
    [Range(PageResponse.MinLimit, PageResponse.MaxLimit)]
    public int Limit { get; init; } = PageResponse.DefaultLimit;

    public string? Cursor { get; init; }
}
