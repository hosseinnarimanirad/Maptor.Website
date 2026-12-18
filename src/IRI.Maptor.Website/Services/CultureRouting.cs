using Microsoft.AspNetCore.Localization;
using Microsoft.Net.Http.Headers;

namespace IRI.Maptor.Website.Services;

/// <summary>
/// Sends culture-less URLs to their culture-prefixed form: "/" -> "/fa/" for a Persian browser,
/// "/docs/x" -> "/en/docs/x". A manual language switch sets a cookie that wins next time.
/// Static files are served before this middleware, so "/css/..." and "/img/..." are untouched.
/// </summary>
public sealed class CultureRedirectMiddleware(RequestDelegate next, SiteOptions options)
{
    public const string CookieName = "maptor.culture";

    public async Task InvokeAsync(HttpContext context)
    {
        var path = context.Request.Path;

        if (!HasCulturePrefix(path) && !IsFrameworkPath(path))
        {
            var culture = PickCulture(context.Request);
            var target = $"/{culture}{(path.HasValue && path.Value != "/" ? path.Value : "/")}{context.Request.QueryString}";

            context.Response.Redirect(target, permanent: false);
            return;
        }

        await next(context);
    }

    private bool HasCulturePrefix(PathString path)
    {
        var first = FirstSegment(path);
        return options.IsSupported(first);
    }

    private static bool IsFrameworkPath(PathString path) =>
        path.StartsWithSegments("/_framework") || path.StartsWithSegments("/_blazor") ||
        path.StartsWithSegments("/_content") || path.StartsWithSegments("/Error") ||
        path.StartsWithSegments("/sitemap.xml") || path.StartsWithSegments("/robots.txt");

    private string PickCulture(HttpRequest request)
    {
        if (request.Cookies.TryGetValue(CookieName, out var fromCookie) && options.IsSupported(fromCookie))
            return fromCookie!.ToLowerInvariant();

        var accepted = request.GetTypedHeaders().AcceptLanguage
            .OrderByDescending(h => h.Quality ?? 1)
            .Select(h => h.Value.Value ?? string.Empty);

        foreach (var lang in accepted)
        {
            var two = lang.Split('-')[0];
            if (options.IsSupported(two))
                return two.ToLowerInvariant();
        }

        return options.DefaultCulture;
    }

    public static string? FirstSegment(PathString path)
    {
        if (!path.HasValue) return null;
        var trimmed = path.Value!.Trim('/');
        var slash = trimmed.IndexOf('/');
        return slash < 0 ? trimmed : trimmed[..slash];
    }
}

/// <summary>Reads the culture from the first path segment ("/fa/docs/..." -> fa).</summary>
public sealed class PathCultureProvider(SiteOptions options) : IRequestCultureProvider
{
    public Task<ProviderCultureResult?> DetermineProviderCultureResult(HttpContext httpContext)
    {
        var first = CultureRedirectMiddleware.FirstSegment(httpContext.Request.Path);

        return Task.FromResult(options.IsSupported(first)
            ? new ProviderCultureResult(first!.ToLowerInvariant())
            : null);
    }
}
