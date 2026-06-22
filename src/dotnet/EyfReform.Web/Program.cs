using EyfReform.Web.Options;
using EyfReform.Web.Services;
using EyfReform.Web.Infrastructure;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<CmsOptions>(builder.Configuration.GetSection(CmsOptions.SectionName));
builder.Services.Configure<SiteOptions>(builder.Configuration.GetSection(SiteOptions.SectionName));
builder.Services.AddMemoryCache();
builder.Services.AddHttpClient();
builder.Services.AddScoped<ICmsContentService, ContentfulCmsContentService>();
builder.Services.AddControllersWithViews();

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/500");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

app.MapGet(
    "/get-help-to-improve-your-practice/send-meeting-the-needs-of-all-children",
    context =>
    {
        context.Response.Redirect("/get-help-to-improve-your-practice/meeting-the-needs-of-all-children", permanent: true);
        return Task.CompletedTask;
    });

var redirectsCandidates = new[]
{
    Path.Combine(app.Environment.ContentRootPath, "redirects", "301_redirects.yml"),
    Path.GetFullPath(Path.Combine(app.Environment.ContentRootPath, "..", "..", "..", "config", "redirects", "301_redirects.yml"))
};
var redirectsPath = redirectsCandidates.FirstOrDefault(File.Exists) ?? redirectsCandidates[0];
var startupLogger = app.Services.GetRequiredService<ILoggerFactory>().CreateLogger("RedirectsStartup");
var redirects = RedirectsLoader.Load(redirectsPath, startupLogger);
foreach (var redirect in redirects)
{
    app.MapGet(
        redirect.Old,
        context =>
        {
            context.Response.Redirect(redirect.New, permanent: true);
            return Task.CompletedTask;
        });
}

app.MapControllers();

app.Run();

public partial class Program;
