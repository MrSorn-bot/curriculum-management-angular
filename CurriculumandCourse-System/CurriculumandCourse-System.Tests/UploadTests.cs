using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using CurriculumandCourse_System.Constants;
using CurriculumandCourse_System.Tests.Infrastructure;

namespace CurriculumandCourse_System.Tests;

/// <summary>A10 (upload root outside the publish folder) and A11 (file signatures).</summary>
public sealed class UploadTests : IDisposable
{
    // Smallest valid PNG header + IHDR start; enough for the signature check.
    private static readonly byte[] PngBytes =
        [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0x0D, 0x49, 0x48, 0x44, 0x52];
    private static readonly byte[] PdfBytes = "%PDF-1.4\n%test\n"u8.ToArray();
    private static readonly byte[] NotAFile = "this is plain text"u8.ToArray();

    private readonly string _uploadRoot = Path.Combine(Path.GetTempPath(), "cc-uploads-" + Guid.NewGuid().ToString("N"));
    private readonly ApiFactory _factory;

    public UploadTests()
    {
        _factory = new ApiFactory().WithSetting("App:UploadRoot", _uploadRoot);
    }

    public void Dispose()
    {
        _factory.Dispose();
        if (Directory.Exists(_uploadRoot))
            Directory.Delete(_uploadRoot, recursive: true);
    }

    private static MultipartFormDataContent Form(string field, string fileName, string contentType, byte[] bytes)
    {
        var file = new ByteArrayContent(bytes);
        file.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        return new MultipartFormDataContent { { file, field, fileName } };
    }

    private async Task<HttpClient> Client(string role)
    {
        var name = $"up-{Guid.NewGuid():N}"[..16];
        await _factory.CreateUserAsync(name, role);
        return await _factory.CreateClientForAsync(name);
    }

    [Fact]
    public async Task Profile_image_is_stored_under_UploadRoot_and_served_at_the_same_url()
    {
        var client = await Client(AppRoles.User);

        var response = await client.PostAsync("api/Auth/me/image", Form("image", "me.png", "image/png", PngBytes));
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());

        var url = (await response.Content.ReadFromJsonAsync<Dictionary<string, string>>())!["profileImageUrl"];
        Assert.StartsWith("/uploads/profiles/", url);
        Assert.True(File.Exists(Path.Combine(_uploadRoot, "profiles", Path.GetFileName(url))));

        var served = await _factory.CreateClient().GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, served.StatusCode);
        Assert.Equal(PngBytes, await served.Content.ReadAsByteArrayAsync());
    }

    [Fact]
    public async Task Text_file_renamed_to_png_is_rejected_with_the_message_the_mobile_app_expects()
    {
        var client = await Client(AppRoles.User);

        var response = await client.PostAsync("api/Auth/me/image", Form("image", "me.png", "image/png", NotAFile));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("Only JPG", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Pdf_upload_checks_content_and_lands_under_UploadRoot()
    {
        var data = await TestData.CreateStructureAsync(_factory);
        var client = await Client(AppRoles.Staff);
        var url = $"api/Curriculums/{data.CurriculumId}/tqf2-files";

        var fake = await client.PostAsync(url, Form("Files", "book.pdf", "application/pdf", NotAFile));
        Assert.Equal(HttpStatusCode.BadRequest, fake.StatusCode);
        Assert.Contains("ไม่ใช่ PDF", await fake.Content.ReadAsStringAsync());

        var real = await client.PostAsync(url, Form("Files", "book.pdf", "application/pdf", PdfBytes));
        Assert.True(real.IsSuccessStatusCode, await real.Content.ReadAsStringAsync());
        Assert.NotEmpty(Directory.GetFiles(Path.Combine(_uploadRoot, "curriculums", "tqf2")));
    }
}
