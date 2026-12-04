
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EduHub.MiniApi;
using EduHub.MiniApi.Tests.Support;

namespace EduHub.MiniApi.Tests.Integration;

/// <summary>
/// 3.2: integration tests through HTTP with ApiFactory.
/// No real PostgreSQL or Redis is required.
/// </summary>
public class ApiTests
{
    // 1. GET twice: first MISS, second HIT.
    [Fact]
    public async Task GetCourses_LanHai_TraMISSVaHIT()
    {
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        var first = await client.GetAsync("/api/v1/courses");
        var second = await client.GetAsync("/api/v1/courses");

        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.OK, second.StatusCode);

        Assert.Equal("MISS", first.Headers.GetValues("X-Cache").Single());
        Assert.Equal("HIT", second.Headers.GetValues("X-Cache").Single());

        Assert.Equal(1, factory.Repository.CoursesQueryCount);
    }

    // 2. POST succeeds: next GET must be MISS again.
    [Fact]
    public async Task PostRegistration_XoaCache_GetSauDoLaMISS()
    {
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        var before = await client.GetFromJsonAsync<List<CourseDto>>(
            "/api/v1/courses");

        var post = await client.PostAsJsonAsync(
            "/api/v1/courses/4/registrations",
            new { memberId = 5 });

        var after = await client.GetAsync("/api/v1/courses");

        Assert.Equal(HttpStatusCode.Created, post.StatusCode);
        Assert.Equal("MISS", after.Headers.GetValues("X-Cache").Single());

        var courses = await after.Content.ReadFromJsonAsync<List<CourseDto>>();

        Assert.Equal(
            before!.Single(c => c.Id == 4).Registered + 1,
            courses!.Single(c => c.Id == 4).Registered);
    }

    // Create a CORS preflight request.
    private static HttpRequestMessage Preflight(string origin) =>
        new(HttpMethod.Options, "/api/v1/courses/1/registrations")
        {
            Headers =
            {
                { "Origin", origin },
                { "Access-Control-Request-Method", "POST" },
                { "Access-Control-Request-Headers", "content-type" }
            }
        };

    // 3. Only the allowed frontend origin gets CORS permission.
    [Fact]
    public async Task Preflight_TuOriginChoPhep_TraHeaderCors()
    {
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        var response = await client.SendAsync(
            Preflight("http://localhost:5173"));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);

        Assert.Equal(
            "http://localhost:5173",
            response.Headers.GetValues("Access-Control-Allow-Origin").Single());

        Assert.Contains(
            "POST",
            response.Headers.GetValues("Access-Control-Allow-Methods").Single());
    }

    [Fact]
    public async Task Preflight_TuOriginLa_KhongCoHeaderAllowOrigin()
    {
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        var response = await client.SendAsync(
            Preflight("http://evil.example"));

        Assert.False(
            response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    // 4. More than 5 write requests must return 429 Problem Details.
    [Fact]
    public async Task PostRegistration_VuotHanMuc_Tra429ProblemDetails()
    {
        await using var factory = new ApiFactory();
        var client = factory.CreateClient();

        for (var i = 0; i < 5; i++)
        {
            await client.PostAsJsonAsync(
                "/api/v1/courses/1/registrations",
                new { memberId = 5 });
        }

        var sixth = await client.PostAsJsonAsync(
            "/api/v1/courses/1/registrations",
            new { memberId = 5 });

        Assert.Equal(HttpStatusCode.TooManyRequests, sixth.StatusCode);

        Assert.Equal(
            "application/problem+json",
            sixth.Content.Headers.ContentType?.MediaType);

        using var document = JsonDocument.Parse(
            await sixth.Content.ReadAsStringAsync());

        Assert.Equal(
            429,
            document.RootElement.GetProperty("status").GetInt32());
    }
}
