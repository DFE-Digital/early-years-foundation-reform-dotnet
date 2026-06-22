using System.Net;
using System.Net.Http.Json;
using EyfReform.Web.Models;
using EyfReform.Web.Options;
using EyfReform.Web.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace EyfReform.Web.Tests;

public sealed class AppIntegrationTests : IClassFixture<TestWebApplicationFactory>
{
    private readonly TestWebApplicationFactory _factory;

    public AppIntegrationTests(TestWebApplicationFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Health_ReturnsOk()
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var payload = await response.Content.ReadFromJsonAsync<Dictionary<string, object>>();
        Assert.NotNull(payload);
        Assert.True(payload.ContainsKey("status"));
    }

    [Fact]
    public async Task NotFoundRoute_ReturnsNotFoundStatus()
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync("/404");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task SettingsPost_SetsAnalyticsCookie_AndRedirects()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var content = new FormUrlEncodedContent(
        [
            new KeyValuePair<string, string>("track_analytics", "Yes"),
            new KeyValuePair<string, string>("return_url", "/")
        ]);

        using var response = await client.PostAsync("/settings", content);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Contains("track_analytics_v2=Yes", response.Headers.GetValues("Set-Cookie").First());
    }

    [Fact]
    public async Task HookChange_ReturnsOk()
    {
        using var client = _factory.CreateClient();
        var payload = new
        {
            sys = new
            {
                id = "abc",
                updatedAt = "2026-06-22T10:00:00Z"
            }
        };

        using var response = await client.PostAsJsonAsync("/change", payload);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task HomePage_ShowsCookieBanner_WhenCookieNotSet()
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Cookies on Help for early years providers", html);
    }

    [Fact]
    public async Task HomePage_HidesCookieBanner_WhenCookieSet()
    {
        using var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Add("Cookie", "track_analytics_v2=Yes");

        using var response = await client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("Cookies on Help for early years providers", html);
    }

    [Fact]
    public async Task HomePage_RendersHeaderAndFooterLinks_FromCms()
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Leadership and management", html);
        Assert.Contains("Safeguarding and welfare", html);
        Assert.Contains("Accessibility statement", html);
    }

    [Fact]
    public async Task AnalyticsScript_RendersOnlyWhenConsentCookiePresent()
    {
        using var noCookieClient = _factory.CreateClient();
        using var noCookieResponse = await noCookieClient.GetAsync("/");
        var noCookieHtml = await noCookieResponse.Content.ReadAsStringAsync();

        using var consentClient = _factory.CreateClient();
        consentClient.DefaultRequestHeaders.Add("Cookie", "track_analytics_v2=Yes");
        using var consentResponse = await consentClient.GetAsync("/");
        var consentHtml = await consentResponse.Content.ReadAsStringAsync();

        Assert.DoesNotContain("clarity.ms/tag", noCookieHtml);
        Assert.Contains("googletagmanager.com/gtag/js?id=G-TEST123", noCookieHtml);
        Assert.Contains("clarity.ms/tag", consentHtml);
    }

    [Fact]
    public async Task YamlRedirects_ReturnPermanentRedirect()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/communication-and-language");

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal("/areas-of-learning/communication-and-language", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task LegacySendRedirect_ReturnsPermanentRedirect()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/get-help-to-improve-your-practice/send-meeting-the-needs-of-all-children");

        Assert.Equal(HttpStatusCode.MovedPermanently, response.StatusCode);
        Assert.Equal("/get-help-to-improve-your-practice/meeting-the-needs-of-all-children", response.Headers.Location?.ToString());
    }

    [Fact]
    public async Task DotInSection_DoesNotMatchPageRoute()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/bad.section");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DotInSlug_DoesNotMatchPageRoute()
    {
        using var client = _factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false
        });

        using var response = await client.GetAsync("/section/bad.slug");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task Resources_AreAvailableInTestingEnvironment()
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync("/resources/ctas.signup");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Resource body", html);
    }

    [Fact]
    public async Task Resources_AreBlockedOutsidePreviewAndTesting()
    {
        using var factory = _factory.WithWebHostBuilder(builder =>
        {
            builder.UseEnvironment("Production");
            builder.ConfigureTestServices(services =>
            {
                services.PostConfigure<CmsOptions>(options =>
                {
                    options.PreviewMode = false;
                });
            });
        });

        using var client = factory.CreateClient();
        using var response = await client.GetAsync("/resources/ctas.signup");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}

public sealed class TestWebApplicationFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ICmsContentService>();
            services.AddScoped<ICmsContentService, FakeCmsContentService>();
            services.PostConfigure<SiteOptions>(options =>
            {
                options.TrackingId = "G-TEST123";
                options.JsUrl = "https://www.googletagmanager.com/gtag/js?id=G-TEST123";
                options.ClarityTrackingId = "test-clarity";
            });
        });
    }
}

internal sealed class FakeCmsContentService : ICmsContentService
{
    public Task<PageContent?> GetPageBySlugAsync(string slug, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<PageContent?>(slug switch
        {
            "home" => new PageContent
            {
                Slug = "home",
                Title = "Home",
                HeroTitle = "Get help for your setting",
                HeroDescription = "Guidance for people who work in early years.",
                Body = "Welcome.",
                Pages =
                [
                    new PageContent { Slug = "leadership-and-management", Title = "Leadership and management" },
                    new PageContent { Slug = "safeguarding-and-welfare", Title = "Safeguarding and welfare" }
                ]
            },
            "footer" => new PageContent
            {
                Slug = "footer",
                Title = "Footer",
                Pages =
                [
                    new PageContent { Slug = "accessibility-statement", Title = "Accessibility statement" },
                    new PageContent { Slug = "terms-and-conditions", Title = "Terms and conditions" }
                ]
            },
            _ => null
        });
    }

    public Task<ResourceContent?> GetResourceByNameAsync(string name, CancellationToken cancellationToken = default)
    {
        return Task.FromResult<ResourceContent?>(new ResourceContent
        {
            Name = name,
            Title = "Test resource",
            Body = "Resource body",
            LinkTo = "#",
            LinkToText = "Read more"
        });
    }

    public void InvalidateCache(DateTimeOffset timestamp)
    {
    }
}
