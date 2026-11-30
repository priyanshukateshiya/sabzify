using System;
using System.Web;
using System.Web.UI;

namespace sabzify
{
    /// <summary>
    /// Step 1 of the customer password reset: collect the address and send an OTP.
    /// </summary>
    public partial class ForgotPassword : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            // Site.Master's hidden search button is the first submit control in the
            // form, so Enter in any field on this page posted back through it - this
            // page's validators never ran and btnSendResetLink_Click never fired.
            Form.DefaultButton = btnSendResetLink.UniqueID;
        }

        protected void btnSendResetLink_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            string email = txtEmail.Text.Trim();

            // The page the emailed link will open, made absolute against THIS
            // request so the link works on whatever host the site is served from.
            // PasswordResetService has no HttpContext and must not guess it.
            Uri resetPage = new Uri(Request.Url, ResolveUrl("~/VerifyPassword.aspx"));

            // ResetAccountType.User is fixed by which page this is - it is not read
            // from the request - so this entry point can only ever start a customer
            // reset, never an administrator one.
            ResetOutcome outcome =
                PasswordResetService.RequestResetLink(email, ResetAccountType.User, false, resetPage);

            if (!outcome.Success)
            {
                // A real problem the visitor can act on: SMTP is down, or they are
                // asking too often. "No such account" never reaches here - that
                // returns Success with the same wording as a real send.
                lblError.CssClass = "auth-alert auth-alert--error";
                lblError.Text = Server.HtmlEncode(outcome.Message);
                lblError.Visible = true;
                return;
            }

            // Remember whose reset this browser is running. The link itself carries
            // everything the next page needs, so this is only a convenience for
            // opening it in the same browser - the landing page trusts the token.
            AuthHelper.SetResetEmail(Session, email);

            // No redirect any more: the next step is in the visitor's inbox, so
            // moving them to a code-entry page would be a dead end.
            lblError.CssClass = "auth-alert auth-alert--success";
            lblError.Text = Server.HtmlEncode(outcome.Message);
            lblError.Visible = true;
            txtEmail.Text = string.Empty;
        }
    }
}
