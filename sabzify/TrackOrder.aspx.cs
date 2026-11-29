using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.UI;

namespace sabzify
{
    public partial class TrackOrder : Page
    {
        /// <summary>
        /// The delivery stages, in order. These are exactly the forward statuses
        /// CK_Orders_Status allows - "Cancelled" is terminal and handled apart,
        /// and the old markup's "Packing" stage is gone because no status of that
        /// name exists for anything to write.
        /// </summary>
        private static readonly string[] Stages =
        {
            "Pending", "Confirmed", "Out for Delivery", "Delivered"
        };

        private static readonly Dictionary<string, string> StageLabels =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Pending", "Order Placed" },
                { "Confirmed", "Confirmed" },
                { "Out for Delivery", "Out for Delivery" },
                { "Delivered", "Delivered" },
                { "Cancelled", "Cancelled" }
            };

        // The "Delivering To" circle was a bare div with only a grey background,
        // so it rendered empty while every account page showed the same member's
        // photo. ResolveOrder below only ever returns an order this customer owns,
        // so the person named beside this avatar is always the signed-in one.
        // Same three properties, same AuthHelper calls, as MyOrders, Wishlist,
        // SavedAddresses, PaymentMethods and Profile.
        protected string AvatarStyle => AuthHelper.ProfileAvatarStyle(Session, this);
        protected string AvatarClass => AuthHelper.ProfileAvatarClass(Session);
        protected string AvatarInitials => AuthHelper.ProfileAvatarInitials(Session);

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireAuth(this);

            if (IsPostBack)
            {
                return;
            }

            Order order = ResolveOrder();

            if (order == null)
            {
                // No order to track - a direct visit, or someone else's order.
                // The page used to show a fixed "SBZ-8924-M" timeline regardless.
                Response.Redirect("~/MyOrders.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            BindOrder(order);
        }

        private void BindOrder(Order order)
        {
            litOrderNumber.Text = Server.HtmlEncode(order.OrderNumber);
            litCustomerName.Text = Server.HtmlEncode(order.CustomerName);
            litDeliveryAddress.Text = Server.HtmlEncode(order.DeliveryAddress);
            litCustomerPhone.Text = Server.HtmlEncode(order.CustomerPhone);

            rptItems.DataSource = order.Items;
            rptItems.DataBind();

            litItemCount.Text = order.ItemCount.ToString(CultureInfo.InvariantCulture);
            litTotal.Text = order.TotalAmount.ToString("0.##", CultureInfo.InvariantCulture);

            List<OrderStatusEntry> history = OrderRepository.GetStatusHistory(order.OrderId);
            List<TrackStage> stages = BuildStages(order, history);

            rptSteps.DataSource = stages;
            rptSteps.DataBind();

            // The green progress line is sized to how far along the order is.
            int done = stages.Count(s => s.CssModifier != "track-step--pending");
            int span = stages.Count <= 1 ? 1 : stages.Count - 1;
            int percent = Math.Max(0, Math.Min(100, (done - 1) * 100 / span));
            trackLineDone.Style["width"] = percent + "%";

            litEta.Text = Server.HtmlEncode(EtaText(order));
        }

        /// <summary>
        /// Turns the order's current status plus its history into the timeline.
        /// A stage is "done" when it is at or before the current status, "current"
        /// when it is the current one, and "pending" after it. The times come from
        /// dbo.OrderStatusHistory where a row exists.
        /// </summary>
        private static List<TrackStage> BuildStages(Order order, List<OrderStatusEntry> history)
        {
            string status = (order.Status ?? string.Empty).Trim();

            // A cancelled order never reaches the later stages, so showing them as
            // pending would imply it is still coming.
            if (string.Equals(status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                OrderStatusEntry placed = FindEntry(history, "Pending");
                OrderStatusEntry cancelled = FindEntry(history, "Cancelled");

                return new List<TrackStage>
                {
                    new TrackStage
                    {
                        Status = "Pending",
                        Label = StageLabels["Pending"],
                        TimeText = TimeOf(placed, order.OrderDate),
                        CssModifier = string.Empty
                    },
                    new TrackStage
                    {
                        Status = "Cancelled",
                        Label = StageLabels["Cancelled"],
                        TimeText = TimeOf(cancelled, DateTime.MinValue),
                        CssModifier = "track-step--current"
                    }
                };
            }

            int currentIndex = Array.FindIndex(Stages,
                s => string.Equals(s, status, StringComparison.OrdinalIgnoreCase));

            if (currentIndex < 0)
            {
                currentIndex = 0;
            }

            var stages = new List<TrackStage>();

            for (int i = 0; i < Stages.Length; i++)
            {
                OrderStatusEntry entry = FindEntry(history, Stages[i]);

                stages.Add(new TrackStage
                {
                    Status = Stages[i],
                    Label = StageLabels[Stages[i]],
                    // Only a stage that has happened gets a time.
                    TimeText = i <= currentIndex
                        ? TimeOf(entry, i == 0 ? order.OrderDate : DateTime.MinValue)
                        : string.Empty,
                    CssModifier = i < currentIndex
                        ? string.Empty
                        : (i == currentIndex ? "track-step--current" : "track-step--pending")
                });
            }

            return stages;
        }

        private static OrderStatusEntry FindEntry(List<OrderStatusEntry> history, string status)
        {
            return history.FirstOrDefault(
                h => string.Equals(h.Status, status, StringComparison.OrdinalIgnoreCase));
        }

        /// <summary>
        /// Stored times are UTC; the timeline is read by a customer in local time.
        /// </summary>
        private static string TimeOf(OrderStatusEntry entry, DateTime fallbackUtc)
        {
            DateTime utc = entry != null ? entry.ChangedDate : fallbackUtc;

            return utc == DateTime.MinValue
                ? string.Empty
                : DateTime.SpecifyKind(utc, DateTimeKind.Utc)
                          .ToLocalTime()
                          .ToString("hh:mm tt", CultureInfo.InvariantCulture);
        }

        private static string EtaText(Order order)
        {
            string status = (order.Status ?? string.Empty).Trim();

            if (string.Equals(status, "Delivered", StringComparison.OrdinalIgnoreCase))
            {
                return "Delivered";
            }

            if (string.Equals(status, "Cancelled", StringComparison.OrdinalIgnoreCase))
            {
                return "This order was cancelled";
            }

            // No courier ETA is recorded anywhere, so the page says what it knows
            // rather than inventing "Arriving at 10:30 AM".
            return string.IsNullOrWhiteSpace(order.DeliverySlot)
                ? "Your order is on its way"
                : "Arriving in the " + order.DeliverySlot.ToLowerInvariant() + " slot";
        }

        /// <summary>The stage icons the original markup used, kept per stage.</summary>
        protected string StageIcon(object status)
        {
            string key = Convert.ToString(status, CultureInfo.InvariantCulture).Trim();

            string path;
            switch (key.ToLowerInvariant())
            {
                case "confirmed":
                    path = "M9 2h6a1 1 0 0 1 1 1v1h2a1 1 0 0 1 1 1v16H5V5a1 1 0 0 1 1-1h2V3a1 1 0 0 1 1-1zm1 2v1h4V4zm-2 7h8v1.6H8zm0 4h8v1.6H8z";
                    break;
                case "out for delivery":
                    path = "M3 5h11v10H3zm12 3h3.5l2.5 3v4h-6zM7 16a2 2 0 1 0 0 4 2 2 0 0 0 0-4zm11 0a2 2 0 1 0 0 4 2 2 0 0 0 0-4z";
                    break;
                case "delivered":
                    path = "M12 3 3 10.5V21h6v-6h6v6h6V10.5z";
                    break;
                case "cancelled":
                    path = "M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm5 13.6L15.6 17 12 13.4 8.4 17 7 15.6 10.6 12 7 8.4 8.4 7 12 10.6 15.6 7 17 8.4 13.4 12z";
                    break;
                default:
                    path = "M9.5 17.6 4 12l1.6-1.6 3.9 3.9L18.4 5.4 20 7z";
                    break;
            }

            return "<svg viewBox=\"0 0 24 24\" aria-hidden=\"true\"><path d=\"" + path + "\" /></svg>";
        }

        /// <summary>
        /// The order named by ?orderId=, but only when the signed-in customer owns
        /// it; otherwise their most recent order.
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

        /// <summary>One rendered stage of the timeline.</summary>
        public sealed class TrackStage
        {
            public string Status { get; set; }
            public string Label { get; set; }
            public string TimeText { get; set; }
            public string CssModifier { get; set; }
        }
    }
}
