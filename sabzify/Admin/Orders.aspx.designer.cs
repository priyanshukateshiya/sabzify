namespace sabzify.Admin
{


    public partial class Orders
    {

        protected global::System.Web.UI.WebControls.Label lblStartDate;

        protected global::System.Web.UI.WebControls.TextBox txtStartDate;

        protected global::System.Web.UI.WebControls.RequiredFieldValidator rfvStartDate;

        protected global::System.Web.UI.WebControls.CompareValidator cvStartDateFormat;

        protected global::System.Web.UI.WebControls.Label lblEndDate;

        protected global::System.Web.UI.WebControls.TextBox txtEndDate;

        protected global::System.Web.UI.WebControls.RequiredFieldValidator rfvEndDate;

        protected global::System.Web.UI.WebControls.CompareValidator cvEndDateFormat;

        protected global::System.Web.UI.WebControls.CompareValidator cvEndAfterStart;

        protected global::System.Web.UI.WebControls.Button btnFilter;

        protected global::System.Web.UI.WebControls.ValidationSummary vsOrderFilter;

        protected global::System.Web.UI.WebControls.Repeater rptOrders;

        protected global::System.Web.UI.WebControls.PlaceHolder phNoOrders;

        protected global::System.Web.UI.WebControls.Repeater rptDailySales;

        protected global::System.Web.UI.WebControls.PlaceHolder phNoSales;

        protected global::System.Web.UI.WebControls.Repeater rptLowStock;

        protected global::System.Web.UI.WebControls.PlaceHolder phNoLowStock;

        protected global::System.Web.UI.WebControls.Repeater rptTopProducts;

        protected global::System.Web.UI.WebControls.PlaceHolder phNoTopProducts;

        protected global::System.Web.UI.WebControls.Panel pnlStatusToast;

        protected global::System.Web.UI.WebControls.Literal litToastText;
    }
}
