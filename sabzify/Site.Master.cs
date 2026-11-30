using System;
using System.Globalization;
using System.Web;
using System.Web.UI;

namespace sabzify
{
    public partial class SiteMaster : MasterPage
    {
        /// <summary>
        /// PreRender, not Load, and that choice is the whole point of this
        /// method's position in the lifecycle.
        ///
        /// The master page is a child control of the Page, so its Load fires
        /// after the content page's Page_Load but BEFORE any control event
        /// handler - Button.Click, Repeater.ItemCommand - because those run
        /// between Load and PreRender. Binding the badge in Load therefore read
        /// the cart as it was before the click that was about to change it, and
        /// the header rendered a stale count:
        ///
        ///   - Wishlist "Move to cart" added a line, badge still showed the old
        ///     number until the next navigation;
        ///   - Vegetables' Add to Cart and its quantity stepper, likewise;
        ///   - Cart's own quantity change, likewise.
        ///
        /// PreRender is the last event before rendering, so by the time this
        /// runs every handler on the page has finished and the count is the one
        /// about to be shown. This is also why it is safe to query here: nothing
        /// after PreRender can change the cart.
        /// </summary>
        protected void Page_PreRender(object sender, EventArgs e)
        {
            BindCartBadge();
        }

        /// <summary>
        /// The header cart count. It was the literal "3" in the markup, shown to
        /// every signed-in visitor whatever was in their cart - including an
        /// empty one. It is the sum of dbo.CartItems.Quantity now, and the badge
        /// is hidden entirely when the cart is empty rather than showing a zero.
        /// </summary>
        private void BindCartBadge()
        {
            if (cartBadge == null)
            {
                return;
            }

            // Read Context.Session, NOT the inherited Session property.
            //
            // Page.Session does not return null when there is no session - it
            // THROWS HttpException("Session state can only be used when
            // enableSessionState is set to true"). That is reachable now that
            // Error.aspx and NotFound.aspx use this master page: a 404 raised
            // while ASP.NET is still mapping the handler (/foo.ashx, /foo.asmx -
            // any extension whose handler cannot be resolved) happens BEFORE
            // AcquireRequestState, so Context.Session is null, and
            // Global.TryServeNotFound's Server.Execute renders this master
            // without a session.
            //
            // Measured before this guard: GET /foo.ashx and /foo.asmx returned
            // 404 with a ZERO-BYTE body - the throw killed the error page, and
            // because TrySkipIisCustomErrors had already been set the IIS
            // fallback was suppressed too. A .aspx 404 was unaffected, which is
            // why it was easy to miss: PageHandlerFactory resolves, so the
            // session is acquired before the file-not-found check runs.
            HttpContext context = Context;
            if (context == null || context.Session == null)
            {
                cartBadge.Visible = false;
                return;
            }

            int userId = AuthHelper.GetCurrentUserId(context.Session);
            if (userId <= 0)
            {
                cartBadge.Visible = false;
                return;
            }

            int count = CartRepository.GetItemCount(userId);

            cartBadge.Visible = count > 0;
            cartBadge.InnerText = count.ToString(CultureInfo.InvariantCulture);
        }
    }
}
