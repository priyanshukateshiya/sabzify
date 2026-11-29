using System;
using System.Collections.Generic;
using System.Web.UI;

namespace sabzify
{
    public partial class PaymentMethods : Page
    {
        // The member card and the account nav that used these five values are
        // AccountSidebar.ascx now, and it asks AuthHelper itself, so this page
        // no longer has a consumer for them. Removed rather than left as dead
        // properties - Profile.aspx and TrackOrder.aspx keep theirs, because
        // their own markup still paints an avatar outside the sidebar.

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireAuth(this);

            if (!IsPostBack)
            {
                BindMethods();
            }
        }

        private void BindMethods()
        {
            List<PaymentMethod> methods = PaymentRepository.GetActiveMethods();

            rptMethods.DataSource = methods;
            rptMethods.DataBind();

            phNoMethods.Visible = methods.Count == 0;
        }
    }
}
