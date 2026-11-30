using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.UI;

namespace sabzify.Admin
{
    public partial class Dashboard : System.Web.UI.Page
    {
        /// <summary>Rows in the two panels. Layout, not business data.</summary>
        private const int RecentOrderCount = 5;
        private const int LowStockCount = 5;

        protected void Page_Load(object sender, EventArgs e)
        {
            // Admin.Master already guards every page in this folder, but the check
            // is repeated here so the page is safe even if it is ever re-pointed
            // at a different master.
            AuthHelper.RequireAdminAuth(this);

            if (!IsPostBack)
            {
                BindStats();
                BindLowStock();
                BindRecentOrders();
            }
        }

        private void BindStats()
        {
            DashboardStats stats = DashboardRepository.GetStats();

            litTotalProducts.Text = stats.TotalProducts.ToString("N0", CultureInfo.InvariantCulture);
            litTotalOrders.Text = stats.TotalOrders.ToString("N0", CultureInfo.InvariantCulture);
            litTotalUsers.Text = stats.TotalUsers.ToString("N0", CultureInfo.InvariantCulture);
            litTodaysSales.Text = stats.TodaysSales.ToString("N2", CultureInfo.InvariantCulture);
        }

        private void BindLowStock()
        {
            // Products at or under ten units, lowest first. The threshold matches
            // the one DashboardRepository counts with.
            List<Product> low = ProductRepository.GetActiveProducts()
                                                 .Where(p => p.StockQuantity <= 10)
                                                 .OrderBy(p => p.StockQuantity)
                                                 .Take(LowStockCount)
                                                 .ToList();

            rptLowStock.DataSource = low;
            rptLowStock.DataBind();

            phNoLowStock.Visible = low.Count == 0;
        }

        private void BindRecentOrders()
        {
            List<RecentOrder> recent = DashboardRepository.GetRecentOrders(RecentOrderCount);

            rptRecentOrders.DataSource = recent;
            rptRecentOrders.DataBind();

            phNoRecentOrders.Visible = recent.Count == 0;
        }
    }
}
