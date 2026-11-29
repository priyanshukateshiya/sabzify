using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace sabzify
{
    public partial class Cart : Page
    {
        private List<CartLine> _lines;

        protected void Page_Load(object sender, EventArgs e)
        {
            // Site.Master's hidden search button is the first submit control in the
            // form, so Enter in any field on this page posted back through it - this
            // page's validators never ran and btnCheckout never fired.
            Form.DefaultButton = btnCheckout.UniqueID;

            AuthHelper.RequireAuth(this);

            if (!IsPostBack)
            {
                BindCart();
            }
        }

        /// <summary>
        /// Loads the cart from the database and renders both the rows and the
        /// money. The summary is computed server-side from the same lines the
        /// rows came from, so the two cannot disagree.
        /// </summary>
        private void BindCart()
        {
            int userId = AuthHelper.GetCurrentUserId(Session);
            _lines = CartRepository.GetLines(userId);

            rptCart.DataSource = _lines;
            rptCart.DataBind();

            // Only lines that can actually be bought count toward the money.
            decimal subtotal = _lines.Where(l => l.IsAvailable).Sum(l => l.LineTotal);
            int itemCount = _lines.Where(l => l.IsAvailable).Sum(l => l.Quantity);

            OrderTotals totals = SettingsRepository.CalculateTotals(subtotal);

            litItemsLabel.Text = string.Format(
                CultureInfo.InvariantCulture,
                "Subtotal ({0} item{1})", itemCount, itemCount == 1 ? string.Empty : "s");
            litSubtotal.Text = Money(totals.Subtotal);
            litDelivery.Text = Money(totals.DeliveryCharge);
            litDiscount.Text = Money(totals.Discount);
            litTotal.Text = Money(totals.Total);

            // The empty state is a CSS class on the wrapper; the script toggles it
            // too, but the first render has to be right on its own.
            cartPage.Attributes["class"] = _lines.Count == 0 ? "cart-page is-empty" : "cart-page";
        }

        /// <summary>Remove. The trash icon used to only hide the card in the DOM.</summary>
        protected void rptCart_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (!string.Equals(e.CommandName, "RemoveItem", StringComparison.Ordinal))
            {
                return;
            }

            int productId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture),
                              out productId))
            {
                return;
            }

            // The repository scopes the delete to this customer's own cart, so a
            // tampered CommandArgument can only ever remove the shopper's own row.
            CartRepository.RemoveItem(AuthHelper.GetCurrentUserId(Session), productId);
            BindCart();
        }

        /// <summary>
        /// Saves an edited quantity. The +/- buttons and the box used to change a
        /// number on screen and nothing else.
        /// </summary>
        protected void Quantity_Changed(object sender, EventArgs e)
        {
            TextBox box = sender as TextBox;
            if (box == null)
            {
                return;
            }

            RepeaterItem row = box.NamingContainer as RepeaterItem;
            if (row == null)
            {
                return;
            }

            HiddenField hidden = row.FindControl("hfProductId") as HiddenField;
            int productId;
            int quantity;

            if (hidden == null ||
                !int.TryParse(hidden.Value, out productId) ||
                !int.TryParse((box.Text ?? string.Empty).Trim(), out quantity))
            {
                return;
            }

            // The repository clamps to live stock and to the per-line maximum, so
            // a hand-edited quantity cannot exceed what is actually sellable.
            CartRepository.SetQuantity(AuthHelper.GetCurrentUserId(Session), productId, quantity);
            BindCart();
        }

        protected void btnCheckout_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            int userId = AuthHelper.GetCurrentUserId(Session);
            List<CartLine> lines = CartRepository.GetLines(userId);

            if (lines.Count == 0)
            {
                ShowCartError("Your cart is empty.");
                return;
            }

            // Re-checked here rather than trusting what was rendered: a product
            // can sell out between the page loading and this click.
            List<CartLine> unavailable = lines.Where(l => !l.IsAvailable).ToList();
            if (unavailable.Count > 0)
            {
                ShowCartError(
                    "Please remove or reduce these before checking out: " +
                    string.Join(", ", unavailable.Select(l => l.ProductName)) + ".");
                return;
            }

            Response.Redirect("~/Checkout.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private void ShowCartError(string message)
        {
            lblCartError.Text = Server.HtmlEncode(message);
            lblCartError.Visible = true;
            BindCart();
        }

        /// <summary>The "Out of Stock" pill, for a line that can no longer be bought.</summary>
        protected string UnavailableBadge(object dataItem)
        {
            CartLine line = dataItem as CartLine;
            if (line == null || line.IsAvailable)
            {
                return string.Empty;
            }

            return "<span class=\"item-out-badge\">" +
                   Server.HtmlEncode(line.UnavailableReason ?? "Unavailable") + "</span>";
        }

        /// <summary>The struck-through previous price, when the product has one.</summary>
        protected string OldPriceMarkup(object oldPrice)
        {
            if (oldPrice == null || oldPrice == DBNull.Value)
            {
                return string.Empty;
            }

            decimal value = Convert.ToDecimal(oldPrice, CultureInfo.InvariantCulture);
            if (value <= 0)
            {
                return string.Empty;
            }

            return "<span class=\"item-old\">&#8377;" +
                   value.ToString("0.##", CultureInfo.InvariantCulture) + "</span>";
        }

        private static string Money(decimal amount)
        {
            return amount.ToString("0.##", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Renders a store setting as a JavaScript number literal for the cart's
        /// client-side recalculator. Invariant culture on purpose: under a comma
        /// -decimal culture "20,5" would be two arguments, not one number.
        /// </summary>
        protected static string SettingsJs(decimal amount)
        {
            return amount.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
