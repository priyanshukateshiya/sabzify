using System;
using System.Net;
using System.Web.UI;

namespace sabzify
{
    /// <summary>
    /// The 404 page, wired up by &lt;customErrors&gt; in Web.config.
    ///
    /// The status code matters as much as the markup: a "page not found" served
    /// as 200 OK tells a crawler the page exists and is empty, and tells a
    /// browser's history and any monitoring that the request succeeded. The
    /// rewrite mode keeps the original URL in the address bar, so the visitor can
    /// see and correct a mistyped link.
    /// </summary>
    public partial class NotFound : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            // customErrors sets this already on the rewrite path; set explicitly
            // so the page is also correct when it is requested directly.
            Response.StatusCode = (int)HttpStatusCode.NotFound;

            // Response.SubStatusCode is deliberately NOT set here. Its setter
            // throws PlatformNotSupportedException unless the app pool runs the
            // IIS 7+ integrated pipeline, so on a Classic-mode pool - a routine
            // setting on shared hosting - every 404 would throw inside the 404
            // page. It bought nothing either way: 0 is already the default.

            // IIS would otherwise discard this body and send its own 404.
            Response.TrySkipIisCustomErrors = true;
        }
    }
}
