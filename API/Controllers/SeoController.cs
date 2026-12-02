using System.Text;
using System.Xml.Linq;
using API.Helpers;
using Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;
using Microsoft.EntityFrameworkCore;

namespace API.Controllers
{
    /// <summary>
    /// robots.txt et sitemap.xml pour les moteurs de recherche. L'adresse publique du site vient de la
    /// configuration "Site:PublicUrl" (ex : https://maisonm.fr) ; sans elle, pas de sitemap.
    /// </summary>
    [ApiController]
    public class SeoController(StoreContext db, IConfiguration config) : ControllerBase
    {
        private static readonly XNamespace Sitemap = "http://www.sitemaps.org/schemas/sitemap/0.9";

        private string? PublicUrl => config["Site:PublicUrl"] is { Length: > 0 } url
            && Uri.TryCreate(url, UriKind.Absolute, out var uri) && uri.Scheme is "https" or "http"
                ? url.TrimEnd('/')
                : null;

        [HttpGet("/robots.txt")]
        public ContentResult Robots()
        {
            var text = new StringBuilder("User-agent: *\nDisallow: /admin\nDisallow: /api/\nAllow: /\n");
            if (PublicUrl is { } url) text.Append($"\nSitemap: {url}/sitemap.xml\n");
            return Content(text.ToString(), "text/plain", Encoding.UTF8);
        }

        [HttpGet("/sitemap.xml")]
        [OutputCache(PolicyName = CachePolicies.Catalog)]
        public async Task<IActionResult> GetSitemap(CancellationToken ct)
        {
            if (PublicUrl is not { } url) return NotFound();

            var paths = new List<string> { "/", "/shop", "/contact", "/mentions-legales" };
            paths.AddRange(await db.ProductCategories.AsNoTracking().Where(c => c.Products.Any(p => p.IsActive))
                .OrderBy(c => c.DisplayOrder).Select(c => "/shop?category=" + c.Slug).ToListAsync(ct));
            paths.AddRange(await db.Products.AsNoTracking().Where(p => p.IsActive)
                .OrderBy(p => p.Id).Select(p => "/shop/" + p.Id).ToListAsync(ct));

            var document = new XDocument(new XElement(Sitemap + "urlset",
                paths.Select(path => new XElement(Sitemap + "url", new XElement(Sitemap + "loc", url + path)))));

            return Content(document.ToString(), "application/xml", Encoding.UTF8);
        }
    }
}
