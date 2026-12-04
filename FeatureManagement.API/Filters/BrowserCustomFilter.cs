using Microsoft.FeatureManagement;

namespace Silinecek.Filters
{
    [FilterAlias("BrowserAgentCheck")] // appsettings.json'da verilen alias isimle çağrılacak
    public class BrowserCustomFilter : IFeatureFilter
    {
        private readonly IHttpContextAccessor _httpContextAccessor;

        public BrowserCustomFilter(IHttpContextAccessor httpContextAccessor)
        {
            _httpContextAccessor = httpContextAccessor;
        }

        public Task<bool> EvaluateAsync(FeatureFilterEvaluationContext context)
        {
            var httpContext = _httpContextAccessor.HttpContext;

            var browser = context.Parameters.Get<BrowserCustomFilterSettings>();


            if (httpContext == null)
            {
                return Task.FromResult(false);
            }
            else
            {
                var userAgent = httpContext.Request.Headers["User-Agent"].ToString();

                if (string.IsNullOrWhiteSpace(userAgent))
                    return Task.FromResult(false);

                if ((browser != null && !string.IsNullOrWhiteSpace(browser.AllowedBrowsers)))
                {
                    var isAllowed = browser.AllowedBrowsers
                        .Split(";", StringSplitOptions.RemoveEmptyEntries)
                        .Any(allowedBrowser => userAgent.Contains(allowedBrowser, StringComparison.OrdinalIgnoreCase));

                    return Task.FromResult(isAllowed);
                }

                return Task.FromResult(true);
            }
        }
    }

    public sealed class BrowserCustomFilterSettings
    {
        public string AllowedBrowsers { get; set; } = default!;
    }
}
