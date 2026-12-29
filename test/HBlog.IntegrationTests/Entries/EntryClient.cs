using System.Net.Http.Json;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using HBlog.IntegrationTests.Media;

namespace HBlog.IntegrationTests.Entries;

/// <summary>One signed-in person working on one site.</summary>
internal sealed record EntryClient(TestUser User, SiteDto Site)
{
    public const string Video = "https://youtu.be/dQw4w9WgXcQ";

    public HttpClient Http => User.Client;
    public string Entries => $"/api/sites/{Site.Id}/entries";
    public string Media => $"/api/sites/{Site.Id}/media";
    public string Tags => $"/api/sites/{Site.Id}/tags";

    public static async Task<EntryClient> StartAsync()
    {
        var user = await ApiFixture.SignUpAsync();
        return new EntryClient(user, await user.CreateSiteAsync());
    }

    public Task<HttpResponseMessage> PostAsync(EntryCreateDto entry) => Http.PostAsJsonAsync(Entries, entry);

    public async Task<EntryDto> CreateAsync(string title = "Hello", string? body = "text", EntryType type = EntryType.Post,
        string? slug = null, List<string>? tags = null, List<EntryItemSaveDto>? items = null)
        => await ReadAsync(await PostAsync(new EntryCreateDto { Type = type, Title = title, Body = body, Slug = slug, Tags = tags, Items = items }));

    public async Task<EntryDto> UpdateAsync(Guid id, EntrySaveDto entry) => await ReadAsync(await Http.PutAsJsonAsync($"{Entries}/{id}", entry));

    public async Task<EntryDto> PublishAsync(Guid id) => await ReadAsync(await Http.PostAsync($"{Entries}/{id}/publish", null));

    public async Task<PagedDto<EntrySummaryDto>> ListAsync(string query = "")
        => (await Http.GetFromJsonAsync<PagedDto<EntrySummaryDto>>(Entries + query))!;

    public Task<HttpResponseMessage> TryUploadAsync(byte[] photo, string fileName = "photo.jpg", string? alt = null)
    {
        var form = new MultipartFormDataContent { { new ByteArrayContent(photo), "File", fileName } };
        if (alt is not null) form.Add(new StringContent(alt), "Alt");
        return Http.PostAsync(Media, form);
    }

    public async Task<MediaDto> UploadAsync(string? alt = null)
    {
        var response = await TryUploadAsync(Photos.Jpeg(60, 40), alt: alt);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<MediaDto>())!;
    }

    private static async Task<EntryDto> ReadAsync(HttpResponseMessage response)
    {
        if (!response.IsSuccessStatusCode)
            throw new HttpRequestException($"{response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<EntryDto>())!;
    }
}
