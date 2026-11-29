using System;
using System.Net;
using System.Web.UI;

namespace sabzify
{
    /// <summary>
    /// The page every unhandled exception ends up on.
    ///
    /// WHY THIS EXISTS
    /// Web.config carries debug="true" and had no &lt;customErrors&gt; section at
    /// all, which is the ASP.NET default of mode="RemoteOnly" - but with
    /// defaultRedirect unset the "remote" case is still the yellow screen, only
    /// without the stack trace, and a 404 was the raw IIS page. Any visitor who
    /// tripped a bug therefore saw framework internals instead of the site.
    ///
    /// Named ErrorPage rather than Error because System.Web.UI.Page already has
    /// an Error event, and a class called Error inheriting Page is needlessly
    /// confusing to read.
    ///
    /// This page deliberately shows NOTHING about the exception. The details are
    /// written to App_Data\errors.log by Global.Application_Error, which also
    /// puts a short reference in HttpContext.Items for this page to display.
    /// </summary>
    public partial class ErrorPage : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            // customErrors uses redirectMode="ResponseRewrite", so this page runs
            // inside the SAME request that failed and can still read what
            // Application_Error left in Context.Items. Under ResponseRedirect it
            // would be a second request and the reference would be gone - which
            // is one of the reasons the rewrite mode is the one configured.
            string reference = Context.Items[Global.ErrorReferenceKey] as string;

            if (!string.IsNullOrEmpty(reference))
            {
                litReference.Text = Server.HtmlEncode(reference);
                phReference.Visible = true;
            }

            // The rewrite preserves whatever status the failure produced, but a
            // request that reaches this page any other way must not be reported
            // to a browser or a crawler as a success.
            if (Response.StatusCode == (int)HttpStatusCode.OK)
            {
                Response.StatusCode = (int)HttpStatusCode.InternalServerError;
            }

            // Without this IIS replaces the body we just rendered with its own
            // error page, and all of the above is thrown away.
            Response.TrySkipIisCustomErrors = true;
        }
    }
}
