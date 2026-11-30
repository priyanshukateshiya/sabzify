using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.Script.Serialization;
using System.Web.UI;

namespace sabzify
{
    public partial class Vegetables : Page
    {
        public string ProductsJson { get; set; } = "[]";

        /// <summary>
        /// The signed-in customer's cart as { "productId": quantity }, so the
        /// client-side grid can show which cards are already in the cart and at
        /// what quantity.
        ///
        /// This used to be an empty object literal in the page's script that
        /// only the current page view ever wrote to, which is why the "in cart"
        /// state vanished the moment you navigated away.
        /// </summary>
        public string CartQuantitiesJson { get; set; } = "{}";

        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                BindCategories();
            }

            BindProducts();
            BindCartState();
        }

        /// <summary>
        /// The category filter list, from dbo.Categories rather than three
        /// hardcoded checkboxes that between them missed the largest category in
        /// the catalogue.
        /// </summary>
        private void BindCategories()
        {
            rptCategories.DataSource = CategoryRepository.GetActive();
            rptCategories.DataBind();
        }

        /// <summary>
        /// The catalogue, serialised for the client-side grid this page already
        /// had. Only the fields that grid uses are sent - the full Product
        /// carries stock levels and descriptions the page never renders.
        /// </summary>
        private void BindProducts()
        {
            List<Product> products = ProductRepository.GetActiveProducts();

            var payload = products.Select(p => new
            {
                p.Id,
                p.Name,
                p.Category,
                p.Price,
                p.OldPrice,
                p.Unit,
                p.ImageUrl,
                p.IsOrganic,
                p.IsSale,
                p.DiscountPercent,
                p.Popularity,
                p.Badge,
                p.StockQuantity,
                InStock = p.StockQuantity > 0
            }).ToList();

            ProductsJson = new JavaScriptSerializer().Serialize(payload);
        }

        /// <summary>
        /// Seeds the grid's cart map from dbo.CartItems - the same rows the Cart
        /// page reads - so the card state reflects the real cart rather than
        /// whatever this one page view happened to click.
        /// </summary>
        private void BindCartState()
        {
            var quantities = new Dictionary<string, int>();

            int userId = AuthHelper.GetCurrentUserId(Session);
            if (userId > 0)
            {
                foreach (CartLine line in CartRepository.GetLines(userId))
                {
                    quantities[line.ProductId.ToString(CultureInfo.InvariantCulture)] = line.Quantity;
                }
            }

            CartQuantitiesJson = new JavaScriptSerializer().Serialize(quantities);
        }

        /// <summary>
        /// Writes an Add to Cart or a stepper change to dbo.CartItems.
        ///
        /// The grid is built in JavaScript, so its buttons cannot be server
        /// controls with CommandArgument the way Wishlist's are. They post the
        /// product and the intent through hidden fields instead, and this
        /// handler goes through the same <see cref="CartRepository"/> every
        /// other page uses.
        ///
        /// Before this existed, "Add to Cart" only set a key in a JavaScript
        /// object and re-rendered the card, so nothing was ever saved and the
        /// Cart page - which reads dbo.CartItems - had nothing to show.
        /// </summary>
        protected void btnCartAction_Click(object sender, EventArgs e)
        {
            int productId;
            if (!int.TryParse((hfCartProductId.Value ?? string.Empty).Trim(),
                              NumberStyles.Integer, CultureInfo.InvariantCulture, out productId) ||
                productId <= 0)
            {
                return;
            }

            int userId = AuthHelper.GetCurrentUserId(Session);
            if (userId <= 0)
            {
                // The client script sends an anonymous visitor to the login page
                // before posting; this covers a session that expired between
                // render and post.
                Response.Redirect("~/Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (string.Equals(hfCartAction.Value, "set", StringComparison.Ordinal))
            {
                int quantity;
                int.TryParse((hfCartQuantity.Value ?? string.Empty).Trim(),
                             NumberStyles.Integer, CultureInfo.InvariantCulture, out quantity);

                // The repository removes the line at zero or less, which is what
                // the stepper's minus button means at a quantity of one.
                CartRepository.SetQuantity(userId, productId, quantity);
            }
            else
            {
                string error;
                if (!CartRepository.AddItem(userId, productId, 1, out error))
                {
                    // Out of stock, or already at the per-line maximum. Saying so
                    // beats a button that silently does nothing.
                    ShowCartMessage(error ?? "That product could not be added to your cart.");
                }
            }

            // Page_Load has already run, so the seed it built predates this
            // change. Rebuild it or the card would render the old quantity.
            BindCartState();
        }

        private void ShowCartMessage(string message)
        {
            litCartMessage.Text = Server.HtmlEncode(message);
            phCartMessage.Visible = true;
        }
    }
}
