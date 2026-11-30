using System;
using System.Web.UI;

namespace sabzify.Admin
{
    /// <summary>
    /// Step 1 of the administrator password reset.
    ///
    /// The only difference from the customer page is ResetAccountType.Admin,
    /// which is fixed here in code: it decides that the address is looked up in
    /// dbo.AdminUsers and nowhere else. A customer address typed into this form
    /// finds nothing and gets the same "if that address has an account" reply as
    /// everything else.
    /// </summary>
    public partial class ForgotPassword : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
        }

        protected void btnSendReset_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            string email = txtEmail.Text.Trim();

            // Absolute against THIS request so the emailed link works on whatever
            // host the site is served from. ResetAccountType.Admin is fixed by
            // which page this is, never read from the request.
            Uri resetPage = new Uri(Request.Url, ResolveUrl("~/Admin/ResetPassword.aspx"));

            ResetOutcome outcome =
                PasswordResetService.RequestResetLink(email, ResetAccountType.Admin, false, resetPage);

            if (!outcome.Success)
            {
                lblError.CssClass = "summary-error";
                lblError.Text = Server.HtmlEncode(outcome.Message);
                lblError.Visible = true;
                return;
            }

            // Kept as a convenience for opening the link in this same browser; the
            // landing page trusts the token in the link, not this.
            AuthHelper.SetResetEmail(Session, email);

            // No redirect: the next step is in the administrator's inbox.
            lblError.CssClass = "summary-success";
            lblError.Text = Server.HtmlEncode(outcome.Message);
            lblError.Visible = true;
            txtEmail.Text = string.Empty;
        }
    }
}
