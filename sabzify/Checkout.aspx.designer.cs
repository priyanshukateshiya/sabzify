namespace sabzify
{


    public partial class Checkout
    {
        protected global::System.Web.UI.WebControls.TextBox txtFullName;

        protected global::System.Web.UI.WebControls.RequiredFieldValidator rfvFullName;

        protected global::System.Web.UI.WebControls.RegularExpressionValidator revFullName;

        protected global::System.Web.UI.WebControls.TextBox txtPhone;

        protected global::System.Web.UI.WebControls.RequiredFieldValidator rfvPhone;

        protected global::System.Web.UI.WebControls.RegularExpressionValidator revPhone;

        protected global::System.Web.UI.WebControls.TextBox txtAddress;

        protected global::System.Web.UI.WebControls.RequiredFieldValidator rfvAddress;

        protected global::System.Web.UI.WebControls.RegularExpressionValidator revAddress;

        protected global::System.Web.UI.WebControls.TextBox txtCity;

        protected global::System.Web.UI.WebControls.RequiredFieldValidator rfvCity;

        protected global::System.Web.UI.WebControls.RegularExpressionValidator revCity;

        protected global::System.Web.UI.WebControls.TextBox txtState;

        protected global::System.Web.UI.WebControls.RequiredFieldValidator rfvState;

        protected global::System.Web.UI.WebControls.RegularExpressionValidator revState;

        protected global::System.Web.UI.WebControls.TextBox txtPincode;

        protected global::System.Web.UI.WebControls.RequiredFieldValidator rfvPincode;

        protected global::System.Web.UI.WebControls.RegularExpressionValidator revPincode;

        protected global::System.Web.UI.WebControls.RadioButtonList rblSlot;

        protected global::System.Web.UI.WebControls.RequiredFieldValidator rfvSlot;

        protected global::System.Web.UI.WebControls.Repeater rptPaymentMethods;

        protected global::System.Web.UI.WebControls.PlaceHolder phNoPaymentMethods;

        protected global::System.Web.UI.WebControls.Repeater rptSummary;

        protected global::System.Web.UI.WebControls.Literal litSubtotal;

        protected global::System.Web.UI.WebControls.Literal litDelivery;

        protected global::System.Web.UI.WebControls.Literal litDiscount;

        protected global::System.Web.UI.WebControls.Literal litTotal;

        protected global::System.Web.UI.WebControls.Label lblCheckoutError;

        protected global::System.Web.UI.WebControls.ValidationSummary vsCheckout;

        protected global::System.Web.UI.WebControls.Button btnPlaceOrder;
    }
}
