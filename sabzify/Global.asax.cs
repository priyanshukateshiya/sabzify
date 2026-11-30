using System;
using System.Security.Cryptography;
using System.Web;
using System.Web.Management;
using System.Web.Optimization;
using System.Web.Routing;
using System.Web.UI;

namespace sabzify
{
    public class Global : HttpApplication
    {
        void Application_Start(object sender, EventArgs e)
        {
            // Code that runs on application startup
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);

            // The data and mail layers report failures through a delegate rather
            // than knowing how this application logs. Assigning it here is the one
            // place that decision is made, and it keeps Db.cs and EmailService.cs
            // free of any dependency on System.Web.
            Db.OnError = LogComponentError;
            EmailService.OnError = LogComponentError;

            // Subscribes the category cache to CategoryRepository.Changed. The
            // repository raises the event and knows nothing about the cache, so
            // this is the one place the two are connected - the same arrangement
            // as the two delegates above.
            CategoryCache.Attach();
        }

        // -----------------------------------------------------------------
        // CSRF protection
        // -----------------------------------------------------------------

        /// <summary>
        /// Per-browser secret that keys the ViewState MAC.
        /// </summary>
        internal const string CsrfCookieName = "SbzCsrf";

        /// <summary>
        /// HttpContext.Items key under which <see cref="Application_Error"/>
        /// leaves the reference it wrote into the error log, for Error.aspx to
        /// show the visitor.
        ///
        /// Items rather than Session: this is per-REQUEST state that exists only
        /// between the failure and the page rendered in its place, and putting it
        /// in Session would leak one request's reference into the next.
        /// </summary>
        public const string ErrorReferenceKey = "SbzErrorReference";

        /// <summary>
        /// Gives every page a ViewStateUserKey before its ViewState is loaded.
        ///
        /// WHY THIS EXISTS
        /// ViewState is MAC-protected, but the MAC is keyed by machineKey alone,
        /// which is the same for every visitor. An attacker could therefore sign
        /// in, harvest __VIEWSTATE and __EVENTVALIDATION from a page in their own
        /// session, and put them in a form on their own site: the victim's
        /// browser attaches the victim's cookies, the MAC still validates, and
        /// the post runs with the victim's identity. That was reproduced against
        /// Profile.aspx - the forged post renamed the victim's account.
        ///
        /// Mixing a per-browser secret into the key makes ViewState minted in one
        /// browser fail validation in another, so the forged post is rejected by
        /// the framework before any page code runs. Set in PreInit because
        /// ViewStateUserKey must be assigned before the page loads ViewState.
        /// </summary>
        void Application_PreRequestHandlerExecute(object sender, EventArgs e)
        {
            Page page = Context == null ? null : Context.Handler as Page;
            if (page == null)
            {
                // Static files, bundles and *.axd handlers have no ViewState.
                return;
            }

            page.PreInit += delegate
            {
                try
                {
                    page.ViewStateUserKey = GetOrCreateCsrfToken(HttpContext.Current);
                }
                catch (Exception ex)
                {
                    LogComponentError(ex, "Global.SetViewStateUserKey");
                }
            };
        }

        /// <summary>
        /// Reads this browser's CSRF secret, minting one on first contact. The
        /// new cookie is mirrored into Request.Cookies so that the very request
        /// that creates it renders ViewState under the same key the browser will
        /// send back - otherwise the first post of a new session would always
        /// fail validation.
        /// </summary>
        internal static string GetOrCreateCsrfToken(HttpContext context)
        {
            if (context == null || context.Request == null)
            {
                return null;
            }

            HttpCookie existing = context.Request.Cookies[CsrfCookieName];
            if (existing != null && !string.IsNullOrEmpty(existing.Value))
            {
                return existing.Value;
            }

            byte[] raw = new byte[32];
            using (RandomNumberGenerator rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(raw);
            }

            string token = Convert.ToBase64String(raw);
            HttpCookie cookie = new HttpCookie(CsrfCookieName, token)
            {
                HttpOnly = true,
                Path = "/",
                // Defence in depth: a Lax cookie is not sent on a cross-site
                // POST at all, so the forged request fails for two reasons.
                SameSite = SameSiteMode.Lax,
                // Only demand TLS when the request already has it; forcing it on
                // a plain-HTTP deployment would drop the cookie entirely.
                Secure = context.Request.IsSecureConnection
            };

            context.Response.Cookies.Set(cookie);
            context.Request.Cookies.Set(cookie);
            return token;
        }

        /// <summary>
        /// Writes a component failure where an operator can find it. Deliberately
        /// tolerant: a logging problem must never turn into a second failure on
        /// top of the one being reported.
        /// </summary>
        private static void LogComponentError(Exception ex, string context)
        {
            if (ex == null)
            {
                return;
            }

            try
            {
                System.Diagnostics.Trace.TraceError(
                    "[Sabzify] {0}: {1}", context ?? "(no context)", ex);

                HttpContext current = HttpContext.Current;
                if (current == null)
                {
                    return;
                }

                string dir = current.Server.MapPath("~/App_Data");
                System.IO.Directory.CreateDirectory(dir);
                System.IO.File.AppendAllText(
                    System.IO.Path.Combine(dir, "errors.log"),
                    string.Format("{0:yyyy-MM-dd HH:mm:ss}  {1}{2}{3}{2}{2}",
                                  DateTime.Now, context, Environment.NewLine, ex));
            }
            catch
            {
                // Intentionally ignored.
            }
        }

        // An upload bigger than httpRuntime maxRequestLength is rejected while
        // ASP.NET is still parsing the request body, long before any page runs, so
        // the page it was posted to cannot report the problem itself. Without this
        // the admin gets a raw "Maximum request length exceeded" error page.
        // Everything else is left to normal error handling.
        void Application_Error(object sender, EventArgs e)
        {
            HttpContext context = Context;
            if (context == null)
            {
                return;
            }

            Exception lastError = context.Server.GetLastError();

            // A ViewState that fails its MAC is either corruption or a forged
            // cross-site post (see Application_PreRequestHandlerExecute). Either
            // way the post must not run. Bounce to the same page as a GET so the
            // visitor gets a fresh, correctly keyed form instead of a stack trace.
            if (IsViewStateFailure(lastError))
            {
                LogComponentError(lastError,
                    "Global.ViewStateValidationFailed " + RedactUrl(context.Request.RawUrl));
                context.Server.ClearError();
                context.Response.Clear();
                context.Response.Redirect(SafeRedirectTarget(context), false);
                CompleteRequest();
                return;
            }

            // A 404 raised by the managed pipeline - a request for an .aspx that
            // does not exist - is served here rather than by <customErrors>.
            //
            // WHY NOT LEAVE IT TO customErrors
            // customErrors uses redirectMode="ResponseRewrite", and a rewrite
            // issued for an error raised BEFORE any handler ran re-enters the
            // whole pipeline - including the FriendlyUrls module, whose
            // AutoRedirectMode is Permanent. FriendlyUrls answers the rewritten
            // /NotFound.aspx with a 301 to /NotFound, the rewrite cannot
            // complete, and ASP.NET gives up with "another exception occurred
            // while executing the custom error page for the first exception".
            // That is the page a remote visitor got for /NoSuchPage.aspx.
            //
            // Server.Execute runs the page directly against the current
            // response, so the routing and redirect modules are not involved and
            // there is nothing for FriendlyUrls to intercept. The status code
            // stays 404 and the url the visitor typed stays in the address bar.
            //
            // The /nonsense case - a url matching no handler at all - never
            // reaches managed code and is handled by <httpErrors> in Web.config.
            if (TryServeNotFound(context, lastError))
            {
                return;
            }

            if (!IsPostTooLarge(lastError))
            {
                // Everything else: record it and let <customErrors> put Error.aspx
                // in front of the visitor.
                //
                // Until now this method returned here, so a genuine bug produced a
                // framework error page and NOTHING in App_Data\errors.log - the one
                // class of failure most worth having a record of was the only one
                // not being written down. Db and EmailService failures were logged
                // because they call Db.Report explicitly; an exception escaping a
                // page was not.
                NoteUnhandledError(context, lastError);
                return;
            }

            // Never read Request.Form, Request.Files or Request.Params here: they
            // re-enter the same multipart parser and throw this exception again.
            // RawUrl comes from the request line, so it is safe - and unlike
            // Request.Path it keeps the query string, so EditProduct?id=7 no
            // longer loses its id and bounce back onto product 1.
            string target = context.Request.RawUrl;
            if (string.IsNullOrEmpty(target))
            {
                target = "~/Home.aspx";
            }
            target += (target.IndexOf('?') >= 0 ? "&" : "?") + "uploadtoolarge=1";

            context.Server.ClearError();
            context.Response.Clear();
            // false => no Response.End, so no ThreadAbortException.
            context.Response.Redirect(target, false);
            CompleteRequest();
        }

        /// <summary>
        /// Renders NotFound.aspx in place of a managed 404 and returns true when
        /// it did. False for anything that is not a 404, and for a 404 it could
        /// not render - in which case the caller carries on and the normal error
        /// handling applies, so a problem here degrades to the old behaviour
        /// rather than to a blank page.
        /// </summary>
        private static bool TryServeNotFound(HttpContext context, Exception error)
        {
            HttpException httpError = null;
            for (Exception current = error; current != null; current = current.InnerException)
            {
                httpError = current as HttpException;
                if (httpError != null)
                {
                    break;
                }
            }

            if (httpError == null || httpError.GetHttpCode() != 404)
            {
                return false;
            }

            try
            {
                context.Response.Clear();
                context.Response.StatusCode = 404;

                // Execute FIRST, and only commit to owning the response once it
                // has succeeded.
                //
                // The original order cleared the error and set
                // TrySkipIisCustomErrors before this call, which inverted the
                // intended fallback: when Execute threw there was no error left
                // for <customErrors> to act on AND IIS had been told to keep its
                // hands off, so the visitor got a 404 with an empty body instead
                // of any error page at all.
                context.Server.Execute("~/NotFound.aspx", false);

                // Past this point the body is ours, so stop IIS replacing it and
                // retire the original error.
                context.Response.TrySkipIisCustomErrors = true;
                context.Server.ClearError();
                CurrentCompleteRequest();
                return true;
            }
            catch (Exception ex)
            {
                // The error has deliberately NOT been cleared, so returning
                // false hands the request back to <customErrors> and then to
                // <httpErrors> - which is what "degrades to the old behaviour"
                // was always meant to mean.
                try
                {
                    context.Response.Clear();
                }
                catch
                {
                    // Already flushed; nothing useful left to do.
                }

                LogComponentError(ex, "Global.TryServeNotFound");
                return false;
            }
        }

        /// <summary>
        /// CompleteRequest on the application handling this request. Static
        /// helpers cannot call the instance method directly.
        /// </summary>
        private static void CurrentCompleteRequest()
        {
            HttpContext context = HttpContext.Current;
            if (context != null && context.ApplicationInstance != null)
            {
                context.ApplicationInstance.CompleteRequest();
            }
        }

        /// <summary>
        /// Writes an unhandled exception to the error log under a short reference
        /// and leaves that reference in <see cref="HttpContext.Items"/> for
        /// Error.aspx to show.
        ///
        /// The reference is what makes a deliberately uninformative error page
        /// workable: the visitor can quote eight characters, and an operator can
        /// find the exact stack trace for them. Nothing about the exception
        /// itself reaches the browser.
        ///
        /// A 404 is not logged. It is an ordinary answer, not a fault, and
        /// logging every scan for /wp-login.php would bury the real failures.
        /// </summary>
        private static void NoteUnhandledError(HttpContext context, Exception error)
        {
            if (error == null)
            {
                return;
            }

            try
            {
                HttpException httpError = error as HttpException;
                if (httpError != null && httpError.GetHttpCode() == 404)
                {
                    return;
                }

                string reference = Guid.NewGuid().ToString("N").Substring(0, 8).ToUpperInvariant();
                context.Items[ErrorReferenceKey] = reference;

                LogComponentError(error,
                    "Global.UnhandledError ref=" + reference + " " +
                    RedactUrl(context.Request == null ? null : context.Request.RawUrl));
            }
            catch
            {
                // Reporting a failure must never become a second failure; the
                // visitor still gets Error.aspx, just without a reference.
            }
        }

        /// <summary>
        /// A url safe to write to the error log: the path, plus the NAMES of the
        /// query-string parameters but none of their values.
        ///
        /// WHY: the password-reset secret travels in the query string as t=, so
        /// logging Request.RawUrl verbatim put a live, usable reset token in
        /// App_Data\errors.log every time a ViewState MAC check failed on
        /// VerifyPassword.aspx - and a stale form or a changed CSRF cookie is
        /// enough to trigger that. The parameter names are kept because knowing
        /// WHICH page and which fields were in play is the whole diagnostic
        /// value; the values are what must not be written down.
        ///
        /// Only the log is redacted. <see cref="SafeRedirectTarget"/> still
        /// returns the full RawUrl, because the visitor has to land back on the
        /// same page with their token intact.
        /// </summary>
        private static string RedactUrl(string rawUrl)
        {
            if (string.IsNullOrEmpty(rawUrl))
            {
                return "(no url)";
            }

            int q = rawUrl.IndexOf('?');
            if (q < 0)
            {
                return rawUrl;
            }

            string path = rawUrl.Substring(0, q);
            string query = rawUrl.Substring(q + 1);
            if (query.Length == 0)
            {
                return path;
            }

            string[] pairs = query.Split('&');
            string[] names = new string[pairs.Length];
            for (int i = 0; i < pairs.Length; i++)
            {
                int eq = pairs[i].IndexOf('=');
                names[i] = (eq < 0 ? pairs[i] : pairs[i].Substring(0, eq)) + "=<redacted>";
            }

            return path + "?" + string.Join("&", names);
        }

        /// <summary>Path to re-issue as a GET after a rejected post.</summary>
        private static string SafeRedirectTarget(HttpContext context)
        {
            string path = context.Request.RawUrl;
            return string.IsNullOrEmpty(path) ? "~/Home.aspx" : path;
        }

        private static bool IsViewStateFailure(Exception ex)
        {
            for (Exception current = ex; current != null; current = current.InnerException)
            {
                if (current is ViewStateException)
                {
                    return true;
                }

                // The MAC failure surfaces as an HttpException whose inner
                // exception is the ViewStateException, but on some paths only
                // the message survives.
                HttpException httpEx = current as HttpException;
                if (httpEx != null && !string.IsNullOrEmpty(httpEx.Message) &&
                    httpEx.Message.IndexOf("viewstate", StringComparison.OrdinalIgnoreCase) >= 0 &&
                    httpEx.Message.IndexOf("MAC", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    return true;
                }
            }

            return false;
        }

        // The page framework may hand back an HttpUnhandledException wrapping the
        // real one, so walk the whole chain.
        private static bool IsPostTooLarge(Exception ex)
        {
            for (Exception current = ex; current != null; current = current.InnerException)
            {
                HttpException httpEx = current as HttpException;
                if (httpEx != null && httpEx.WebEventCode == WebEventCodes.RuntimeErrorPostTooLarge)
                {
                    return true;
                }
            }

            return false;
        }
    }
}
