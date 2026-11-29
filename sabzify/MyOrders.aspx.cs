using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.UI;

namespace sabzify
{
    public partial class MyOrders : Page
    {
        // The member card and the account nav that used these five values are
        // AccountSidebar.ascx now, and it asks AuthHelper itself, so this page
        // no longer has a consumer for them. Removed rather than left as dead
        // properties - Profile.aspx and TrackOrder.aspx keep theirs, because
        // their own markup still paints an avatar outside the sidebar.

        /// <summary>The order shown in the large card. Null when there are none.</summary>
        protected Order FeaturedOrder { get; private set; }

        /// <summary>
        /// Product images for the featured order's chips, keyed by product id.
        /// Fetched once per render rather than per chip.
        /// </summary>
        private Dictionary<int, string> _itemImages = new Dictionary<int, string>();

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireAuth(this);

            if (!IsPostBack)
            {
                BindOrders();
            }
        }

        private void BindOrders()
        {
            User user = AuthHelper.GetCurrentUser(Session);
            if (user == null)
            {
                return;
            }

            List<Order> orders = OrderRepository.GetOrdersForUser(user.UserId, user.Email);

            phHasOrders.Visible = orders.Count > 0;
            phNoOrders.Visible = orders.Count == 0;

            if (orders.Count == 0)
            {
                return;
            }

            FeaturedOrder = orders[0];
            BindFeatured(FeaturedOrder);

            rptOtherOrders.DataSource = orders.Skip(1).ToList();
            rptOtherOrders.DataBind();
        }

        private void BindFeatured(Order order)
        {
            phFeatured.Visible = true;

            ordPill.Attributes["class"] = "orders-pill " + StatusPillClass(order.Status);
            litFeaturedStatus.Text = Server.HtmlEncode(order.Status);
            litFeaturedNumber.Text = Server.HtmlEncode(order.OrderNumber);
            litFeaturedDate.Text = order.OrderDateText;
            litFeaturedPayment.Text = Server.HtmlEncode(order.PaymentMethod);
            litFeaturedTotal.Text = order.TotalAmount.ToString("N2", CultureInfo.InvariantCulture);
            litFeaturedCount.Text = order.ItemCount == 1 ? "1 item" : order.ItemCount + " items";

            lnkFeaturedBill.NavigateUrl = "Bill.aspx?orderId=" + Server.UrlEncode(order.OrderNumber);
            lnkFeaturedTrack.NavigateUrl = "TrackOrder.aspx?orderId=" + Server.UrlEncode(order.OrderNumber);

            // Only an order that has not shipped can still be cancelled. This was
            // a button with no handler and a confirmation that did nothing.
            btnCancelOrder.Visible = CanCancel(order.Status);

            LoadItemImages(order);

            rptFeaturedItems.DataSource = order.Items;
            rptFeaturedItems.DataBind();
        }

        /// <summary>
        /// Looks up the images for the featured order's lines in one pass. A line
        /// whose ProductId is null - the seeded orders have six - falls back to
        /// the catalogue placeholder.
        /// </summary>
        private void LoadItemImages(Order order)
        {
            _itemImages = new Dictionary<int, string>();

            foreach (OrderItem item in order.Items)
            {
                if (!item.ProductId.HasValue || _itemImages.ContainsKey(item.ProductId.Value))
                {
                    continue;
                }

                Product product = ProductRepository.GetById(item.ProductId.Value);
                if (product != null && !string.IsNullOrWhiteSpace(product.ImageUrl))
                {
                    _itemImages[item.ProductId.Value] = product.ImageUrl;
                }
            }
        }

        protected string ItemImageUrl(object productId)
        {
            int id;
            string path;

            if (productId != null && productId != DBNull.Value &&
                int.TryParse(Convert.ToString(productId, CultureInfo.InvariantCulture), out id) &&
                _itemImages.TryGetValue(id, out path))
            {
                return ResolveUrl("~/" + path);
            }

            return ResolveUrl("~/Content/Images/tomato.png");
        }

        protected void btnCancelOrder_Click(object sender, EventArgs e)
        {
            User user = AuthHelper.GetCurrentUser(Session);
            if (user == null)
            {
                return;
            }

            // The order is resolved from the database again, and only the
            // customer's own most recent order can be cancelled - the id is never
            // taken from the request.
            Order order = OrderRepository.GetOrdersForUser(user.UserId, user.Email).FirstOrDefault();

            if (order == null || !CanCancel(order.Status))
            {
                ShowError("That order can no longer be cancelled.");
                BindOrders();
                return;
            }

            if (!OrderRepository.UpdateStatus(order.OrderId, "Cancelled", null, "Cancelled by customer"))
            {
                ShowError("We could not cancel that order. Please try again.");
            }

            BindOrders();
        }

        /// <summary>
        /// Only an order that has not left the warehouse. Matches the five
        /// statuses CK_Orders_Status allows.
        /// </summary>
        private static bool CanCancel(string status)
        {
            string value = (status ?? string.Empty).Trim();
            return string.Equals(value, "Pending", StringComparison.OrdinalIgnoreCase)
                || string.Equals(value, "Confirmed", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Maps an order status to the pill style the page already defines. The
        /// markup used to hardcode one class per card.
        /// </summary>
        protected static string StatusPillClass(object status)
        {
            switch (Convert.ToString(status, CultureInfo.InvariantCulture).Trim().ToLowerInvariant())
            {
                case "delivered": return "orders-pill--done";
                case "out for delivery": return "orders-pill--shipping";
                case "cancelled": return "orders-pill--cancelled";
                case "confirmed": return "orders-pill--shipping";
                default: return "orders-pill--pending";
            }
        }

        private void ShowError(string message)
        {
            lblOrdersError.Text = Server.HtmlEncode(message);
            lblOrdersError.Visible = true;
        }
    }
}
