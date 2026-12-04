
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
using EduHub.MiniApi;
using EduHub.MiniApi.Caching;
using EduHub.MiniApi.Data;
using EduHub.MiniApi.Rules;

var builder = WebApplication.CreateBuilder(args);

// ---- Database ---------------------------------------------------------------------------------
var connectionString = builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Missing ConnectionStrings:Default");

builder.Services.AddNpgsqlDataSource(connectionString);
builder.Services.AddScoped<IEduHubRepository, NpgsqlEduHubRepository>();

// ---- Redis Cache ------------------------------------------------------------------------------
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("Redis");
    options.InstanceName = "eduhub:";
});

builder.Services.AddScoped<CourseService>();

// ---- CORS -------------------------------------------------------------------------------------
const string CorsPolicy = "EduHubWeb";

var allowedOrigins = builder.Configuration
    .GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? [];

builder.Services.AddCors(options =>
    options.AddPolicy(CorsPolicy, policy => policy
        .WithOrigins(allowedOrigins)
        .WithMethods("GET", "POST", "PATCH")
        .WithHeaders("Content-Type")
        .WithExposedHeaders("X-Cache")
        .SetPreflightMaxAge(TimeSpan.FromMinutes(10))));

// ---- Rate Limiting -----------------------------------------------------------------------------
builder.Services.AddProblemDetails();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;

    options.AddFixedWindowLimiter("writes", limiter =>
    {
        limiter.PermitLimit =
            builder.Configuration.GetValue("RateLimiting:PermitLimit", 5);

        limiter.Window = TimeSpan.FromSeconds(
            builder.Configuration.GetValue("RateLimiting:WindowSeconds", 60));

        limiter.QueueLimit = 0;
    });

    options.OnRejected = async (context, ct) =>
    {
        var http = context.HttpContext;

        if (context.Lease.TryGetMetadata(
            MetadataName.RetryAfter, out var retryAfter))
        {
            http.Response.Headers.RetryAfter =
                ((int)Math.Ceiling(retryAfter.TotalSeconds)).ToString();
        }

        await http.RequestServices
            .GetRequiredService<IProblemDetailsService>()
            .WriteAsync(new ProblemDetailsContext
            {
                HttpContext = http,
                ProblemDetails =
                {
                    Type = "https://tools.ietf.org/html/rfc6585#section-4",
                    Title = "Too Many Requests",
                    Status = StatusCodes.Status429TooManyRequests,
                    Detail = "Too many write requests. Please wait and try again."
                }
            });
    };
});

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

// ---- HTTPS ------------------------------------------------------------------------------------
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}

// CORS must run before Rate Limiting.
app.UseCors(CorsPolicy);
app.UseRateLimiter();

var api = app.MapGroup("/api/v1");

// ---- GET /api/v1/courses ----------------------------------------------------------------------
// 200 + X-Cache: HIT | MISS

api.MapGet("/courses", async (
    CourseService courses,
    HttpContext http,
    CancellationToken ct) =>
{
    var result = await courses.GetCoursesAsync(ct);

    http.Response.Headers["X-Cache"] =
        result.FromCache ? "HIT" : "MISS";

    return Results.Ok(result.Courses);
});

// ---- POST /api/v1/courses/{courseId}/registrations --------------------------------------------
// 201 | 400 | 404 | 409 | 429

api.MapPost("/courses/{courseId:int}/registrations", async (
    int courseId,
    CreateRegistrationRequest body,
    IEduHubRepository repo,
    CourseService courses,
    CancellationToken ct) =>
{
    if (body.MemberId <= 0)
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["memberId"] = ["memberId must be a positive integer."]
        });
    }

    var seats = await repo.GetSeatsAsync(courseId, ct);

    if (seats is null)
        return NotFound($"Course {courseId} does not exist.");

    if (!await repo.MemberExistsAsync(body.MemberId, ct))
        return NotFound($"Member {body.MemberId} does not exist.");

    if (!RegistrationRules.HasSeat(seats.Capacity, seats.Active))
    {
        return Conflict(
            "Course is full",
            $"Course {courseId} has no seats left.");
    }

    var created = await repo.CreateRegistrationAsync(
        body.MemberId, courseId, ct);

    if (created is null)
    {
        return Conflict(
            "Duplicate registration",
            $"Member {body.MemberId} has already registered for course {courseId}.");
    }

    // Database write succeeded: invalidate the cached course list.
    await courses.InvalidateAsync(ct);

    return Results.Created(
        $"/api/v1/registrations/{created.Id}", created);
}).RequireRateLimiting("writes");

// ---- PATCH /api/v1/registrations/{id} ----------------------------------------------------------
// 200 | 400 | 404 | 409 | 429

api.MapPatch("/registrations/{id:int}", async (
    int id,
    UpdateStatusRequest body,
    IEduHubRepository repo,
    CourseService courses,
    CancellationToken ct) =>
{
    if (!RegistrationRules.IsValidTargetStatus(body.Status))
    {
        return Results.ValidationProblem(new Dictionary<string, string[]>
        {
            ["status"] = ["status must be 'confirmed' or 'cancelled'."]
        });
    }

    var current = await repo.GetRegistrationAsync(id, ct);

    if (current is null)
        return NotFound($"Registration {id} does not exist.");

    if (!RegistrationRules.CanChangeStatus(current.Status, body.Status!))
    {
        return Conflict(
            "Invalid status change",
            $"Registration {id} cannot change from '{current.Status}' to '{body.Status}'.");
    }

    await repo.UpdateStatusAsync(id, body.Status!, ct);

    // Seat counts changed: invalidate the cached course list.
    await courses.InvalidateAsync(ct);

    return Results.Ok(current with { Status = body.Status! });
}).RequireRateLimiting("writes");

app.Run();

// ---- Problem Details helpers ------------------------------------------------------------------

static IResult NotFound(string detail) =>
    Results.Problem(
        title: "Not Found",
        detail: detail,
        statusCode: StatusCodes.Status404NotFound,
        type: "https://tools.ietf.org/html/rfc9110#section-15.5.5");

static IResult Conflict(string title, string detail) =>
    Results.Problem(
        title: title,
        detail: detail,
        statusCode: StatusCodes.Status409Conflict,
        type: "https://tools.ietf.org/html/rfc9110#section-15.5.10");

// Lets the test project use WebApplicationFactory<Program>.
public partial class Program { }
