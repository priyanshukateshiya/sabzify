using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using System.Web.Optimization;
using System.Web.UI;

namespace sabzify
{
    public class BundleConfig
    {
        // For more information on Bundling, visit https://go.microsoft.com/fwlink/?LinkID=303951
        public static void RegisterBundles(BundleCollection bundles)
        {
            RegisterJQueryScriptManager();

            bundles.Add(new ScriptBundle("~/bundles/WebFormsJs").Include(
                            "~/Scripts/WebForms/WebForms.js",
                            "~/Scripts/WebForms/WebUIValidation.js",
                            "~/Scripts/WebForms/MenuStandards.js",
                            "~/Scripts/WebForms/Focus.js",
                            "~/Scripts/WebForms/GridView.js",
                            "~/Scripts/WebForms/DetailsView.js",
                            "~/Scripts/WebForms/TreeView.js",
                            "~/Scripts/WebForms/WebParts.js"));

            // Order is very important for these files to work, they have explicit dependencies
            bundles.Add(new ScriptBundle("~/bundles/MsAjaxJs").Include(
                    "~/Scripts/WebForms/MsAjax/MicrosoftAjax.js",
                    "~/Scripts/WebForms/MsAjax/MicrosoftAjaxApplicationServices.js",
                    "~/Scripts/WebForms/MsAjax/MicrosoftAjaxTimer.js",
                    "~/Scripts/WebForms/MsAjax/MicrosoftAjaxWebForms.js"));

            // Use the Development version of Modernizr to develop with and learn from. Then, when you’re
            // ready for production, use the build tool at https://modernizr.com to pick only the tests you need
            bundles.Add(new ScriptBundle("~/bundles/modernizr").Include(
                            "~/Scripts/modernizr-*"));

            // Turned on explicitly rather than left to follow <compilation debug>.
            //
            // With it off, the style bundle declared in Bundle.config rendered one
            // plain <link href="/Content/Site.css"> with no version on the URL, and
            // IIS sends no Cache-Control for static files. A browser therefore kept
            // serving a stylesheet it had cached before an edit: a CSS fix could be
            // deployed and simply not appear until the visitor pressed Ctrl+F5.
            //
            // Optimised, the same bundle renders as /Content/css?v=<content hash>.
            // The hash is computed from the bundled content, so the URL changes on
            // the next request after any edit to Site.css or bootstrap.css and the
            // browser is forced to refetch - while still caching aggressively in
            // between, which is what made the stale copy possible in the first place.
            //
            // Both bundled files live in ~/Content/, the same folder as the bundle's
            // own virtual path, so the two relative url('Images/...') references in
            // Site.css still resolve to /Content/Images/ and need no
            // CssRewriteUrlTransform.
            BundleTable.EnableOptimizations = true;

            // ...but without the stylesheet minifier.
            //
            // The CSS minifier in Microsoft.AspNet.Web.Optimization predates CSS
            // custom properties. bootstrap.css declares 898 of them and Site.css
            // another 14, so minification fails outright on "--bs-blue: #0d6efd"
            // and the framework falls back to the unminified text with roughly
            // 1,700 lines of CSS1062 error comments prepended: the bundle came out
            // 393 KB against 275 KB of source. The JavaScript bundles minify
            // cleanly and keep their transforms.
            //
            // Clearing the transform keeps what this change is actually for - one
            // request instead of two, and a content-hashed URL that changes when
            // the CSS changes - and serves the stylesheets verbatim.
            Bundle styles = bundles.GetBundleFor("~/Content/css");
            if (styles != null)
            {
                styles.Transforms.Clear();
            }
        }

        public static void RegisterJQueryScriptManager()
        {
            ScriptManager.ScriptResourceMapping.AddDefinition("jquery",
                new ScriptResourceDefinition
                {
                    Path = "~/scripts/jquery-3.7.0.min.js",
                    DebugPath = "~/scripts/jquery-3.7.0.js",
                    CdnPath = "http://ajax.aspnetcdn.com/ajax/jQuery/jquery-3.7.0.min.js",
                    CdnDebugPath = "http://ajax.aspnetcdn.com/ajax/jQuery/jquery-3.7.0.js"
                });
        }
    }
}