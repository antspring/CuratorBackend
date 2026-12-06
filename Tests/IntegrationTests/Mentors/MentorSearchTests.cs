using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Domain.Catalogs;
using Domain.Users;
using IntegrationTests.Infrastructure;
using IntegrationTests.Mentees;

namespace IntegrationTests.Mentors;

public sealed class MentorSearchTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Path = "/api/v1/mentors";
    private const string RequestsPath = "/api/v1/mentorship-requests";

    [Fact]
    public async Task List_PaginatesCardsWithStableTieBreaksAndExcludesCurrentMentor()
    {
        var catalogs = await factory.CatalogsAsync();
        var mentee = await CreateMenteeAsync(catalogs);
        var mentorInput = MentorInput(catalogs);
        var (first, firstId) = await CreateMentorAsync(mentorInput);
        var (_, secondId) = await CreateMentorAsync(mentorInput);
        var (_, experiencedId) = await CreateMentorAsync(mentorInput with { Price = "2000.00" });
        var page = await mentee.GetFromJsonAsync<SearchPage>($"{Path}?limit=1");
        Assert.NotNull(page);
        var firstCard = Assert.Single(page.Items).Mentor;
        var cheapMentors = new[] { firstId, secondId }.Order().ToArray();
        Assert.Equal(cheapMentors[0], firstCard.UserId);
        Assert.Equal(2, firstCard.Skills.Length);
        Assert.All(firstCard.Skills, skill => Assert.False(string.IsNullOrWhiteSpace(skill.Level.Name)));

        var cursor = Uri.EscapeDataString(Assert.IsType<string>(page.NextCursor));
        var next = await mentee.GetFromJsonAsync<SearchPage>($"{Path}?limit=2&cursor={cursor}");
        Assert.NotNull(next);
        Assert.Equal([cheapMentors[1], experiencedId], next.Items.Select(item => item.Mentor.UserId));
        Assert.Null(next.NextCursor);
        var request = await mentee.PostAsJsonAsync(RequestsPath, new { mentorId = firstId, durationMonths = 1 });
        Assert.Equal(HttpStatusCode.Created, request.StatusCode);
        (await first.PostAsync($"{request.Headers.Location}/accept", null)).EnsureSuccessStatusCode();
        var following = await mentee.GetFromJsonAsync<SearchPage>(Path);
        Assert.NotNull(following);
        Assert.Equal([secondId, experiencedId], following.Items.Select(item => item.Mentor.UserId));
        Assert.Equal(HttpStatusCode.OK, (await mentee.GetAsync($"{Path}/{firstId}")).StatusCode);
    }

    [Fact]
    public async Task List_RequiresMenteeProfileAndValidCursor()
    {
        var (newUser, _) = await factory.SignedInClientAsync();
        var catalogs = await factory.CatalogsAsync();
        var mentee = await CreateMenteeAsync(catalogs);
        var (mentor, tokens) = await factory.SignedInClientAsync();
        await factory.AddRoleAsync(tokens.Account.Id, Roles.Mentor);
        await RefreshRoleAsync(mentor, tokens, Roles.Mentor);

        Assert.Equal(HttpStatusCode.Unauthorized, (await factory.CreateClient().GetAsync(Path)).StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, (await mentor.GetAsync(Path)).StatusCode);
        var incomplete = await newUser.GetAsync(Path);
        Assert.Equal(HttpStatusCode.Conflict, incomplete.StatusCode);
        Assert.Equal("profile_incomplete", (await incomplete.ReadAsync<ProblemDto>()).Code);

        var invalid = await mentee.GetAsync($"{Path}?cursor=invalid");
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal("invalid_cursor", (await invalid.ReadAsync<ProblemDto>()).Code);
    }

    private async Task<HttpClient> CreateMenteeAsync(Dictionary<string, List<Guid>> catalogs)
    {
        var (client, tokens) = await factory.SignedInClientAsync();
        var skillId = catalogs[CatalogKinds.Skills][0];
        var input = new MenteeProfileInput(ProfileTestData.Personal(catalogs), [skillId],
            [new(skillId, catalogs[CatalogKinds.SkillLevels][0])], [catalogs[CatalogKinds.MenteeTasks][0]],
            catalogs[CatalogKinds.Formats][0], catalogs[CatalogKinds.Availability][0], null, null,
            [new(null, "Освоить ASP.NET Core и собрать учебный API", catalogs[CatalogKinds.GoalDeadlines][0], [])]);
        (await client.PutAsJsonAsync("/api/v1/me/mentee-profile", input)).EnsureSuccessStatusCode();
        await RefreshRoleAsync(client, tokens, Roles.Mentee);
        return client;
    }

    private async Task<(HttpClient Client, Guid Id)> CreateMentorAsync(MentorProfileInput input)
    {
        var (client, tokens) = await factory.SignedInClientAsync();
        (await client.PutAsJsonAsync("/api/v1/me/mentor-profile", input)).EnsureSuccessStatusCode();
        await RefreshRoleAsync(client, tokens, Roles.Mentor);
        return (client, tokens.Account.Id);
    }

    private static async Task RefreshRoleAsync(HttpClient client, TokenPairDto tokens, string role)
    {
        var response = await client.RefreshAsync(tokens.RefreshToken);
        response.EnsureSuccessStatusCode();
        var fresh = await response.ReadAsync<TokenPairDto>();
        Assert.Contains(role, fresh.Account.Roles);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", fresh.AccessToken);
    }

    private static MentorProfileInput MentorInput(Dictionary<string, List<Guid>> catalogs) =>
        new(ProfileTestData.Personal(catalogs), catalogs[CatalogKinds.Positions][0], catalogs[CatalogKinds.Experience][1],
            [new(catalogs[CatalogKinds.Skills][0], catalogs[CatalogKinds.SkillLevels][0]),
             new(catalogs[CatalogKinds.Skills][1], catalogs[CatalogKinds.SkillLevels][1])],
            [catalogs[CatalogKinds.MentoringDirections][0]], catalogs[CatalogKinds.Formats][0], catalogs[CatalogKinds.Availability][0],
            catalogs[CatalogKinds.PricingModels][0], "1500.00", true);

    private sealed record SearchItem(MentorCardDto Mentor);

    private sealed record SearchPage(SearchItem[] Items, string? NextCursor);
}
