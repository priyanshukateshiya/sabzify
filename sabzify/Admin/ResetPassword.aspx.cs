using System;
using System.Web.UI;

namespace sabzify.Admin
{
    /// <summary>
    /// Step 3 of the administrator password reset: set the new password.
    ///
    /// Reachable only when the database says this browser's address has a token
    /// that has been verified and not yet spent. The account whose password
    /// changes is read from that token's own AccountId, so nothing the browser
    /// sends can redirect the change at another account.
    /// </summary>
    public partial class ResetPassword : System.Web.UI.Page
    {
        private const ResetAccountType Audience = ResetAccountType.Admin;

        private string ResetEmail
        {
            get { return AuthHelper.GetResetEmail(Session); }
        }

        /// <summary>
        /// The secret from an emailed reset link, or null on the older
        /// code-verified path. Read from the query string on every request - the
        /// form posts back to this same url - so it never has to go into
        /// ViewState and be echoed into the page source.
        ///
        /// It is only a candidate: PasswordResetService hashes it against the
        /// stored salt and matches a live token server-side before anything
        /// changes, and takes the account from that token's own AccountId.
        /// </summary>
        private string LinkToken
        {
            get
            {
                string token = Request.QueryString["t"];
                return string.IsNullOrWhiteSpace(token) ? null : token.Trim();
            }
        }

        private string LinkEmail
        {
            get
            {
                string email = Request.QueryString["e"];
                return string.IsNullOrWhiteSpace(email) ? null : email.Trim();
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            // A visitor arriving from the emailed link has the token as their
            // credential, so the session-based gate below does not apply to them -
            // they have a fresh browser and no verified session by design.
            if (LinkToken != null && LinkEmail != null)
            {
                return;
            }

            // Checked on every request, not just the first: the form used to be
            // directly addressable with no email entered and no code verified.
            if (!IsRequestStillValid())
            {
                Response.Redirect("~/Admin/ForgotPassword.aspx", true);
            }
        }

        protected void btnResetPassword_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            ResetOutcome outcome;

            if (LinkToken != null && LinkEmail != null)
            {
                // One transaction: the token is checked (existence, expiry, single
                // use, attempt count) and the password written together.
                outcome = PasswordResetService.VerifyOtpAndResetPassword(
                    LinkEmail, LinkToken, txtNewPassword.Text, Audience);

                if (!outcome.Success)
                {
                    lblResetError.Text =
                        "That reset link is not valid, or it has expired. Please start again.";
                    lblResetError.Visible = true;
                    return;
                }
            }
            else
            {
                string email = ResetEmail;
                if (string.IsNullOrWhiteSpace(email))
                {
                    ShowExpired();
                    return;
                }

                outcome = PasswordResetService.ResetVerifiedPassword(email, txtNewPassword.Text, Audience);

                if (!outcome.Success)
                {
                    lblResetError.Text = Server.HtmlEncode(outcome.Message);
                    lblResetError.Visible = true;
                    return;
                }
            }

            // Single use: the token is already spent in the database, and the
            // browser's marker goes with it.
            AuthHelper.ClearResetRequest(Session);

            Response.Redirect("~/Admin/Login.aspx?reset=1", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        private bool IsRequestStillValid()
        {
            string email = ResetEmail;
            return !string.IsNullOrWhiteSpace(email)
                   && PasswordResetService.HasVerifiedRequest(email, Audience);
        }

        private void ShowExpired()
        {
            lblResetError.Text = "Your reset session has expired. Please start again.";
            lblResetError.Visible = true;
        }
    }
}
