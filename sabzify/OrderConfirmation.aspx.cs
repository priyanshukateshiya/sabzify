using System;
using System.Globalization;
using System.Linq;
using System.Web.UI;

namespace sabzify
{
    public partial class OrderConfirmation : Page
    {
        private Order _order;

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireAuth(this);

            _order = ResolveOrder();

            if (_order == null)
            {
                // No order to confirm - a direct visit, or an order that is not
                // this customer's. Previously the page showed a fixed "OR62051"
                // for Rs 850.00 to anyone who opened it.
                Response.Redirect("~/MyOrders.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            if (!IsPostBack)
            {
                litOrderNumber.Text = Server.HtmlEncode(_order.OrderNumber);
                litPaymentMethod.Text = Server.HtmlEncode(_order.PaymentMethod);
                litDeliveryAddress.Text = Server.HtmlEncode(_order.DeliveryAddress);
                litTotalAmount.Text = _order.TotalAmount.ToString("0.00", CultureInfo.InvariantCulture);

                litDeliveryNote.Text = string.IsNullOrWhiteSpace(_order.DeliverySlot)
                    ? "We will confirm your delivery time shortly"
                    : Server.HtmlEncode("Expected delivery in the " +
                                        _order.DeliverySlot.ToLowerInvariant() + " slot");
            }
        }

        protected void btnTrackOrder_Click(object sender, EventArgs e)
        {
            if (_order == null)
            {
                return;
            }

            Response.Redirect(
                "~/TrackOrder.aspx?orderId=" + Server.UrlEncode(_order.OrderNumber), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        /// <summary>
        /// The order named by ?orderId=, but only when it belongs to the signed-in
        /// customer. Falls back to their most recent order so a refresh after
        /// checkout still shows something sensible.
        /// </summary>
        private Order ResolveOrder()
        {
            User user = AuthHelper.GetCurrentUser(Session);
            if (user == null)
            {
                return null;
            }

            string orderNumber = Request.QueryString["orderId"];

            if (string.IsNullOrWhiteSpace(orderNumber))
            {
                return OrderRepository.GetOrdersForUser(user.UserId, user.Email).FirstOrDefault();
            }

            Order order = OrderRepository.GetOrderByNumber(orderNumber.Trim());
            if (order == null)
            {
                return null;
            }

            bool owned = order.UserId.HasValue && user.UserId > 0
                ? order.UserId.Value == user.UserId
                : string.Equals(order.CustomerEmail, user.Email, StringComparison.OrdinalIgnoreCase);

            return owned ? order : null;
        }
    }
}
