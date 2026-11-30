using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace sabzify.Admin
{
    public partial class Orders : System.Web.UI.Page
    {
        /// <summary>Rows per panel. Layout, not business data.</summary>
        private const int RecentOrderCount = 10;
        private const int DailySalesDays = 7;
        private const int TopProductCount = 5;
        private const int LowStockCount = 5;
        private const int LowStockThreshold = 10;

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireAdminAuth(this);

            if (!IsPostBack)
            {
                BindAll();
            }
        }

        protected void btnFilter_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            BindAll();
        }

        private void BindAll()
        {
            DateTime? from;
            DateTime? to;
            ReadDateFilter(out from, out to);

            BindOrders(from, to);
            BindDailySales(from, to);
            BindLowStock();
            BindTopProducts(from, to);
        }

        /// <summary>
        /// Parses the two date boxes. The CompareValidators already reject a
        /// malformed date, but the values are re-parsed here rather than trusted:
        /// client validation can be skipped, and both are optional on first load.
        /// Culture="en-US" on the page is what makes mm/dd/yyyy the agreed format.
        /// </summary>
        private void ReadDateFilter(out DateTime? from, out DateTime? to)
        {
            from = ParseDate(txtStartDate.Text);
            to = ParseDate(txtEndDate.Text);

            // A reversed range would silently return nothing; swap it instead.
            if (from.HasValue && to.HasValue && from.Value > to.Value)
            {
                DateTime swap = from.Value;
                from = to;
                to = swap;
            }
        }

        private static DateTime? ParseDate(string value)
        {
            DateTime parsed;
            if (!string.IsNullOrWhiteSpace(value) &&
                DateTime.TryParse(value.Trim(), CultureInfo.GetCultureInfo("en-US"),
                                  DateTimeStyles.None, out parsed))
            {
                return parsed.Date;
            }

            return null;
        }

        private void BindOrders(DateTime? from, DateTime? to)
        {
            // The date range goes to the server now. This used to ask for every
            // order with every line and then drop the out-of-range ones here,
            // which meant fetching the whole table to show ten rows.
            List<Order> orders = OrderRepository.Search(null, null, from, to);

            List<Order> page = orders.Take(RecentOrderCount).ToList();

            rptOrders.DataSource = page;
            rptOrders.DataBind();

            phNoOrders.Visible = page.Count == 0;
        }

        /// <summary>
        /// Selects each row's current status in its dropdown. Done here rather
        /// than with a SelectedValue binding because an unexpected status would
        /// throw from the markup; this ignores it instead.
        /// </summary>
        protected void rptOrders_ItemDataBound(object sender, RepeaterItemEventArgs e)
        {
            if (e.Item.ItemType != ListItemType.Item && e.Item.ItemType != ListItemType.AlternatingItem)
            {
                return;
            }

            Order order = e.Item.DataItem as Order;
            DropDownList list = e.Item.FindControl("ddlStatus") as DropDownList;

            if (order == null || list == null)
            {
                return;
            }

            ListItem match = list.Items.FindByValue(order.Status);
            if (match != null)
            {
                list.ClearSelection();
                match.Selected = true;
            }
        }

        /// <summary>
        /// Saves a status change. The dropdowns used to be AutoPostBack="false"
        /// with no handler at all - the only thing a change did was flash a
        /// "Status updated" toast.
        /// </summary>
        protected void Status_Changed(object sender, EventArgs e)
        {
            DropDownList list = sender as DropDownList;
            if (list == null)
            {
                return;
            }

            RepeaterItem row = list.NamingContainer as RepeaterItem;
            if (row == null)
            {
                return;
            }

            HiddenField hidden = row.FindControl("hfOrderId") as HiddenField;
            int orderId;

            if (hidden == null || !int.TryParse(hidden.Value, out orderId))
            {
                return;
            }

            int adminUserId = AuthHelper.GetCurrentAdminId(Session);

            // Writes Orders.Status and an OrderStatusHistory row in one
            // transaction, so the current status and the tracking timeline the
            // customer sees cannot disagree.
            bool changed = OrderRepository.UpdateStatus(
                orderId, list.SelectedValue,
                adminUserId > 0 ? (int?)adminUserId : null,
                "Changed from the admin orders screen");

            pnlStatusToast.Visible = true;
            litToastText.Text = changed ? "Status updated" : "Status unchanged";

            BindAll();
        }

        private void BindDailySales(DateTime? from, DateTime? to)
        {
            List<DailySales> sales = DashboardRepository.GetDailySales(from, to, DailySalesDays);

            rptDailySales.DataSource = sales;
            rptDailySales.DataBind();

            phNoSales.Visible = sales.Count == 0;
        }

        private void BindLowStock()
        {
            List<Product> low = ProductRepository.GetActiveProducts()
                                                 .Where(p => p.StockQuantity <= LowStockThreshold)
                                                 .OrderBy(p => p.StockQuantity)
                                                 .Take(LowStockCount)
                                                 .ToList();

            rptLowStock.DataSource = low;
            rptLowStock.DataBind();

            phNoLowStock.Visible = low.Count == 0;
        }

        private void BindTopProducts(DateTime? from, DateTime? to)
        {
            List<TopProduct> top = DashboardRepository.GetTopProducts(from, to, TopProductCount);

            rptTopProducts.DataSource = top;
            rptTopProducts.DataBind();

            phNoTopProducts.Visible = top.Count == 0;
        }
    }
}
