using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SqlClient;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace sabzify
{
    public partial class Wishlist : Page
    {
        // The member card and the account nav that used these five values are
        // AccountSidebar.ascx now, and it asks AuthHelper itself, so this page
        // no longer has a consumer for them. Removed rather than left as dead
        // properties - Profile.aspx and TrackOrder.aspx keep theirs, because
        // their own markup still paints an avatar outside the sidebar.

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireAuth(this);

            if (!IsPostBack)
            {
                BindWishlist();
            }
        }

        private void BindWishlist()
        {
            List<CartLine> items = GetWishlist(AuthHelper.GetCurrentUserId(Session));

            rptWishlist.DataSource = items;
            rptWishlist.DataBind();

            // The empty panel and the grid are decided here. The script that used
            // to do it counted cards it had just removed from the DOM.
            bool any = items.Count > 0;
            wlGrid.Visible = any;
            wlEmpty.Attributes["class"] = any ? "wl-empty" : "wl-empty is-shown";
        }

        protected void rptWishlist_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int userId = AuthHelper.GetCurrentUserId(Session);
            int productId;

            if (userId <= 0 ||
                !int.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture),
                              out productId))
            {
                return;
            }

            if (string.Equals(e.CommandName, "RemoveItem", StringComparison.Ordinal))
            {
                // Scoped to this customer's own rows inside the repository, so a
                // tampered CommandArgument cannot touch anyone else's wishlist.
                RemoveFromWishlist(userId, productId);
                BindWishlist();
                return;
            }

            if (!string.Equals(e.CommandName, "MoveToCart", StringComparison.Ordinal))
            {
                return;
            }

            string error;
            if (!CartRepository.AddItem(userId, productId, 1, out error))
            {
                // The item stays on the wishlist when it could not be added - a
                // "move" that loses the item would be worse than a failed move.
                ShowMessage(error ?? "That item could not be moved to your cart.", false);
                BindWishlist();
                return;
            }

            RemoveFromWishlist(userId, productId);

            // is-shown is what the stylesheet reveals the toast with; without it
            // the element renders but stays transparent.
            wlToast.Visible = true;
            wlToast.Attributes["class"] = "wl-toast is-shown";

            ShowMessage("Moved to your cart.", true);
            BindWishlist();
        }

        /// <summary>The organic / discount pill, from the live catalogue row.</summary>
        protected string BadgeMarkup(object dataItem)
        {
            CartLine line = dataItem as CartLine;
            if (line == null)
            {
                return string.Empty;
            }

            if (!line.IsAvailable)
            {
                return "<span class=\"wl-badge\">" +
                       Server.HtmlEncode(line.UnavailableReason ?? "Unavailable") + "</span>";
            }

            return string.Empty;
        }

        private void ShowMessage(string message, bool success)
        {
            lblWishlistMessage.Text = Server.HtmlEncode(message);
            lblWishlistMessage.Visible = true;
            lblWishlistMessage.CssClass = success ? "wl-message wl-message--ok" : "wl-message wl-message--err";
        }

        // -----------------------------------------------------------------
        // dbo.WishlistItems - data access
        //
        // This was WishlistRepository.cs, a standalone class file. It is here
        // because this page was its only caller, so the separate file bought
        // nothing: one indirection and one more file to open. The other
        // repositories stay separate because they have between 3 and 10 callers
        // each, and AuthHelper has 47 - merging those would mean copying the
        // same code into every page that needs it.
        //
        // Connection handling, parameterisation, transactions and the DBNull
        // readers still come from Db.cs. Only the SQL and the projection that
        // belong to THIS page moved here.
        //
        // Wishlist.aspx was in the main navigation but its four cards were
        // literal markup - the page declared no server controls at all, and the
        // products it showed matched no row in the catalogue.
        //
        // Only the (UserId, ProductId) pair is stored; everything shown comes
        // from the live catalogue, so a wishlist entry cannot drift away from
        // the product it points at.
        // -----------------------------------------------------------------

        /// <summary>
        /// A customer's wishlist, newest first, joined to the catalogue. Inactive
        /// products are kept visible but marked unavailable by
        /// <see cref="CartLine.IsAvailable"/>, rather than silently vanishing.
        /// </summary>
        private static List<CartLine> GetWishlist(int userId)
        {
            if (userId <= 0)
            {
                return new List<CartLine>();
            }

            return Db.SafeRead(
                () => Db.Query(
                    @"SELECT  w.WishlistItemId AS CartItemId, w.ProductId,
                              p.Name, p.Unit, p.ImageUrl, p.Price, p.OldPrice,
                              p.StockQuantity, p.Status, 1 AS Quantity
                      FROM    dbo.WishlistItems w
                      JOIN    dbo.Products p ON p.ProductId = w.ProductId
                      WHERE   w.UserId = @UserId
                      ORDER BY w.AddedDate DESC, w.WishlistItemId DESC;",
                    p => p.Add("@UserId", SqlDbType.Int).Value = userId,
                    reader => new CartLine
                    {
                        CartItemId = Db.GetInt32(reader, "CartItemId"),
                        ProductId = Db.GetInt32(reader, "ProductId"),
                        ProductName = Db.GetString(reader, "Name"),
                        Unit = Db.GetString(reader, "Unit"),
                        ImageUrl = Db.GetString(reader, "ImageUrl"),
                        Price = Db.GetDecimal(reader, "Price"),
                        OldPrice = Db.GetNullableDecimal(reader, "OldPrice"),
                        Quantity = Db.GetInt32(reader, "Quantity", 1),
                        StockQuantity = Db.GetInt32(reader, "StockQuantity"),
                        Status = Db.GetString(reader, "Status")
                    }),
                new List<CartLine>(),
                "Wishlist.GetWishlist");
        }

        /// <summary>
        /// Deletes one entry. Scoped to the signed-in customer's own rows, which
        /// is why a tampered CommandArgument cannot touch anyone else's wishlist.
        /// </summary>
        private static bool RemoveFromWishlist(int userId, int productId)
        {
            if (userId <= 0 || productId <= 0)
            {
                return false;
            }

            try
            {
                return Db.Execute(
                    @"DELETE FROM dbo.WishlistItems
                      WHERE UserId = @UserId AND ProductId = @ProductId;",
                    p =>
                    {
                        p.Add("@UserId", SqlDbType.Int).Value = userId;
                        p.Add("@ProductId", SqlDbType.Int).Value = productId;
                    }) > 0;
            }
            catch (SqlException ex)
            {
                Db.Report(ex, "Wishlist.RemoveFromWishlist");
                return false;
            }
        }

        // -----------------------------------------------------------------
        // The add side of the feature, which NOTHING currently calls.
        //
        // Kept, not deleted. There is no "add to wishlist" control anywhere in
        // the application - not on ProductDetails, not on the Vegetables grid -
        // so today a wishlist can only be read and emptied, never filled. These
        // three are the working half of that missing feature rather than dead
        // code, and they are where the button will need them.
        // -----------------------------------------------------------------

        private static int GetWishlistCount(int userId)
        {
            if (userId <= 0)
            {
                return 0;
            }

            return Db.SafeRead(
                () => Db.Scalar(
                    "SELECT COUNT(*) FROM dbo.WishlistItems WHERE UserId = @UserId;",
                    p => p.Add("@UserId", SqlDbType.Int).Value = userId, 0),
                0,
                "Wishlist.GetWishlistCount");
        }

        private static bool WishlistContains(int userId, int productId)
        {
            if (userId <= 0 || productId <= 0)
            {
                return false;
            }

            return Db.SafeRead(
                () => Db.Scalar(
                    @"SELECT COUNT(*) FROM dbo.WishlistItems
                      WHERE UserId = @UserId AND ProductId = @ProductId;",
                    p =>
                    {
                        p.Add("@UserId", SqlDbType.Int).Value = userId;
                        p.Add("@ProductId", SqlDbType.Int).Value = productId;
                    }, 0) > 0,
                false,
                "Wishlist.WishlistContains");
        }

        /// <summary>
        /// Adds a product if it is not already there. UQ_WishlistItems_UserProduct
        /// means a double post cannot create two rows; the NOT EXISTS makes that
        /// outcome a no-op rather than an exception.
        /// </summary>
        private static bool AddToWishlist(int userId, int productId)
        {
            if (userId <= 0 || productId <= 0)
            {
                return false;
            }

            try
            {
                return Db.Execute(
                    @"INSERT dbo.WishlistItems (UserId, ProductId)
                      SELECT @UserId, @ProductId
                      WHERE NOT EXISTS (SELECT 1 FROM dbo.WishlistItems
                                        WHERE UserId = @UserId AND ProductId = @ProductId);",
                    p =>
                    {
                        p.Add("@UserId", SqlDbType.Int).Value = userId;
                        p.Add("@ProductId", SqlDbType.Int).Value = productId;
                    }) > 0;
            }
            catch (SqlException ex)
            {
                // 2627/2601: the race the NOT EXISTS above usually wins. Already
                // on the list is a success as far as the caller is concerned.
                if (ex.Number == 2627 || ex.Number == 2601)
                {
                    return true;
                }

                Db.Report(ex, "Wishlist.AddToWishlist");
                return false;
            }
        }

        /// <summary>Adds if absent, removes if present. Reports the new state.</summary>
        private static bool ToggleWishlist(int userId, int productId)
        {
            if (WishlistContains(userId, productId))
            {
                RemoveFromWishlist(userId, productId);
                return false;
            }

            AddToWishlist(userId, productId);
            return true;
        }
    }
}
