using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace sabzify
{
    public partial class ProductDetails : Page
    {
        /// <summary>Cards in the "Pairs Well With" strip. Layout, not business data.</summary>
        private const int PairCount = 4;

        public Product CurrentProduct { get; set; }

        /// <summary>
        /// The product image, normalised once. ImageUrl is stored verbatim from the
        /// admin form, so "~/" + value produced "~//Content/..." for a rooted path and
        /// "~/https://..." for an absolute one; every src/data-src on this page reads
        /// this property instead of concatenating.
        /// </summary>
        public string ProductImageUrl
        {
            get
            {
                string raw = CurrentProduct == null ? null : CurrentProduct.ImageUrl;
                if (string.IsNullOrWhiteSpace(raw))
                {
                    return ResolveUrl("~/Content/Images/tomato.png");
                }

                raw = raw.Trim();
                if (raw.StartsWith("http://") || raw.StartsWith("https://") || raw.StartsWith("//"))
                {
                    return raw;
                }

                return ResolveUrl("~/" + raw.TrimStart('~', '/'));
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            // Site.Master's hidden search button is the first submit control in the
            // form, so Enter in any field on this page posted back through it - this
            // page's validators never ran and btnAddToCart_Click never fired.
            Form.DefaultButton = btnAddToCart.UniqueID;

            AuthHelper.RequireAuth(this);

            string requestedId = Request.QueryString["id"];
            int id = 1;
            if (!string.IsNullOrEmpty(requestedId))
            {
                int.TryParse(requestedId, out id);
            }

            CurrentProduct = GetActiveProduct(id);

            // With no id at all this page has always shown the first product; keep that.
            if (CurrentProduct == null && string.IsNullOrEmpty(requestedId))
            {
                CurrentProduct = GetActiveProduct(1);
            }

            // An id that names nothing, or a product the admin set to Inactive, must not
            // stay purchasable by URL - Vegetables.aspx already delists it.
            if (CurrentProduct == null)
            {
                Response.Redirect("~/Vegetables.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            // The quantity ceiling is the product's real stock, not a hardcoded 10.
            int cap = Math.Min(10, CurrentProduct.StockQuantity);
            rvQty.MaximumValue = Math.Max(1, cap).ToString();
            rvQty.ErrorMessage = cap > 0 ? "Quantity must be 1\u2013" + cap : "Out of stock";
            btnAddToCart.Enabled = cap > 0;
            btnBuyNow.Enabled = cap > 0;

            if (!IsPostBack)
            {
                BindPairs();
            }
        }

        /// <summary>
        /// The "Pairs Well With" strip. It was four hardcoded cards at prices
        /// that matched no catalogue row - Red Onion was listed at Rs 45 when the
        /// catalogue says Rs 30 - with "+" buttons that did nothing at all.
        ///
        /// Other active products from the same category, which is the nearest
        /// honest reading of "pairs well with" that the data can support. No
        /// recommendation table exists and inventing one is out of scope.
        /// </summary>
        private void BindPairs()
        {
            List<Product> pairs = ProductRepository.GetActiveProducts()
                .Where(p => p.CategoryId == CurrentProduct.CategoryId
                            && p.Id != CurrentProduct.Id
                            && p.StockQuantity > 0)
                .OrderByDescending(p => p.Popularity)
                .Take(PairCount)
                .ToList();

            // Too few in this category to fill the strip: top up with the most
            // popular products from anywhere, rather than leaving gaps.
            if (pairs.Count < PairCount)
            {
                var taken = new HashSet<int>(pairs.Select(p => p.Id)) { CurrentProduct.Id };

                pairs.AddRange(ProductRepository.GetActiveProducts()
                    .Where(p => !taken.Contains(p.Id) && p.StockQuantity > 0)
                    .OrderByDescending(p => p.Popularity)
                    .Take(PairCount - pairs.Count));
            }

            rptPairs.DataSource = pairs;
            rptPairs.DataBind();
        }

        /// <summary>
        /// The "+" button on a pair card. Adds one unit to the cart.
        /// </summary>
        protected void rptPairs_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (!string.Equals(e.CommandName, "AddPair", StringComparison.Ordinal))
            {
                return;
            }

            int productId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument,
                              System.Globalization.CultureInfo.InvariantCulture), out productId))
            {
                return;
            }

            int userId = AuthHelper.GetCurrentUserId(Session);
            if (userId <= 0)
            {
                Response.Redirect("~/Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            string error;
            if (!CartRepository.AddItem(userId, productId, 1, out error))
            {
                cvCart.Text = error ?? "That product could not be added to your cart.";
                cvCart.IsValid = false;
                return;
            }

            Response.Redirect("~/Cart.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected void btnAddToCart_Click(object sender, EventArgs e)
        {
            if (!AddRequestedQuantityToCart())
            {
                return;
            }

            Response.Redirect("~/Cart.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected void btnBuyNow_Click(object sender, EventArgs e)
        {
            if (!AddRequestedQuantityToCart())
            {
                return;
            }

            Response.Redirect("~/Checkout.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        /// <summary>
        /// Writes the line to dbo.CartItems. Both buttons go through here - they
        /// used to redirect without saving anything, which is why the cart always
        /// showed the same three hardcoded rows whatever was "added".
        /// </summary>
        private bool AddRequestedQuantityToCart()
        {
            if (!Page.IsValid || !CanOrderRequestedQuantity())
            {
                return false;
            }

            int userId = AuthHelper.GetCurrentUserId(Session);
            if (userId <= 0)
            {
                // RequireAuth in Page_Load has already redirected in the normal
                // case; this covers a session that expired between render and post.
                Response.Redirect("~/Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return false;
            }

            int quantity;
            int.TryParse((txtQty.Text ?? string.Empty).Trim(), out quantity);

            string error;
            if (!CartRepository.AddItem(userId, CurrentProduct.Id, quantity, out error))
            {
                cvCart.Text = error ?? "That product could not be added to your cart.";
                cvCart.IsValid = false;
                return false;
            }

            return true;
        }

        /// <summary>
        /// Enabled="false" on the two buttons is only a hint - a crafted post still
        /// reaches the handler - so the status and stock rules are re-checked here.
        /// </summary>
        private bool CanOrderRequestedQuantity()
        {
            int qty;
            return CurrentProduct != null
                && IsActive(CurrentProduct)
                && int.TryParse((txtQty.Text ?? "").Trim(), out qty)
                && qty >= 1
                && qty <= Math.Min(10, CurrentProduct.StockQuantity);
        }

        private static Product GetActiveProduct(int id)
        {
            Product product = ProductRepository.GetById(id);
            return IsActive(product) ? product : null;
        }

        private static bool IsActive(Product product)
        {
            return product != null
                && string.Equals(product.Status, "Active", StringComparison.OrdinalIgnoreCase);
        }
    }
}
