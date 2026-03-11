using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using OwaMfaGateway.Models;
using OwaMfaGateway.Services;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<MfaOptions>(builder.Configuration.GetSection("Mfa"));
builder.Services.AddSingleton<IUserDirectoryService, InMemoryUserDirectoryService>();
builder.Services.AddSingleton<IOtpStore, InMemoryOtpStore>();
builder.Services.AddSingleton<ITotpService, TotpService>();
builder.Services.AddSingleton<ISmsSender, MockSmsSender>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/mfa/login";
        options.AccessDeniedPath = "/mfa/login";
        options.Cookie.Name = "OWA_MFA";
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorization();
builder.Services.AddReverseProxy().LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapGet("/health", () => Results.Ok(new { ok = true }));

app.MapGet("/mfa/login", () => Results.Content(LoginHtml, "text/html; charset=utf-8"));

app.MapPost("/mfa/challenge", async (HttpContext ctx, IUserDirectoryService userDirectory, IOtpStore otpStore, ISmsSender smsSender, IConfiguration config) =>
{
    var form = await ctx.Request.ReadFormAsync();
    var username = form["username"].ToString().Trim();

    if (string.IsNullOrWhiteSpace(username))
    {
        return Results.BadRequest("username required");
    }

    var user = userDirectory.GetByUsername(username);
    if (user is null)
    {
        await Task.Delay(Random.Shared.Next(150, 250));
        return Results.BadRequest("user not found");
    }

    ctx.TempSetUsername(username);

    if (!user.AppBound)
    {
        var otpLength = config.GetValue<int>("Mfa:OtpLength", 6);
        var otpTtl = config.GetValue<int>("Mfa:OtpTtlSeconds", 300);
        var otp = otpStore.Issue(username, otpTtl, otpLength);
        await smsSender.SendAsync(user.PhoneNumber, $"您的 OWA MFA 验证码为：{otp}，有效期 {otpTtl / 60} 分钟。");
    }

    return Results.Redirect("/mfa/verify");
});

app.MapGet("/mfa/verify", (HttpContext ctx, IUserDirectoryService userDirectory) =>
{
    var username = ctx.TempGetUsername();
    if (username is null)
    {
        return Results.Redirect("/mfa/login");
    }

    var user = userDirectory.GetByUsername(username);
    var html = VerifyHtml.Replace("{{MODE}}", user?.AppBound == true ? "Authenticator APP" : "短信验证码");
    return Results.Content(html, "text/html; charset=utf-8");
});

app.MapPost("/mfa/verify", async (HttpContext ctx, IUserDirectoryService userDirectory, IOtpStore otpStore, ITotpService totpService) =>
{
    var username = ctx.TempGetUsername();
    if (username is null)
    {
        return Results.Redirect("/mfa/login");
    }

    var form = await ctx.Request.ReadFormAsync();
    var code = form["code"].ToString().Trim();
    var user = userDirectory.GetByUsername(username);

    if (user is null)
    {
        return Results.BadRequest("invalid user");
    }

    var valid = user.AppBound
        ? user.TotpSecret is not null && totpService.Validate(user.TotpSecret, code)
        : otpStore.Verify(username, code);

    if (!valid)
    {
        return Results.BadRequest("invalid code");
    }

    var identity = new ClaimsIdentity(
        [new Claim(ClaimTypes.Name, username), new Claim("amr", "mfa")],
        CookieAuthenticationDefaults.AuthenticationScheme);

    await ctx.SignInAsync(new ClaimsPrincipal(identity));
    ctx.TempClearUsername();

    return Results.Redirect("/owa/");
});

app.MapReverseProxy(proxyPipeline =>
{
    proxyPipeline.Use(async (ctx, next) =>
    {
        if (!ctx.User.Identity?.IsAuthenticated ?? true)
        {
            ctx.Response.Redirect("/mfa/login");
            return;
        }

        await next();
    });
});

app.Run();

static class SessionHelper
{
    private const string Key = "OWA_MFA_PENDING";

    public static void TempSetUsername(this HttpContext ctx, string username)
        => ctx.Response.Cookies.Append(Key, username, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Lax,
            MaxAge = TimeSpan.FromMinutes(10)
        });

    public static string? TempGetUsername(this HttpContext ctx)
        => ctx.Request.Cookies.TryGetValue(Key, out var username) ? username : null;

    public static void TempClearUsername(this HttpContext ctx)
        => ctx.Response.Cookies.Delete(Key);
}


const string LoginHtml = """
<!doctype html><html><body><h2>Exchange OWA MFA 登录</h2>
<form method='post' action='/mfa/challenge'>
<label>用户名：<input name='username' /></label>
<button type='submit'>下一步</button>
</form></body></html>
""";

const string VerifyHtml = """
<!doctype html><html><body><h2>第二因子验证 ({{MODE}})</h2>
<form method='post' action='/mfa/verify'>
<label>验证码：<input name='code' maxlength='6' /></label>
<button type='submit'>验证</button>
</form></body></html>
""";
