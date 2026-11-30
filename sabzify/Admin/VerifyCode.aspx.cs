using System;
using System.Globalization;
using System.Web.UI;

namespace sabzify.Admin
{
    /// <summary>
    /// Step 2 of the administrator password reset: the six OTP boxes.
    ///
    /// The address is taken from this browser's session, which Admin/ForgotPassword
    /// set - it is never posted. Without a live token for that address the page
    /// is not reachable at all, so the OTP gate cannot be stepped around by typing
    /// the URL.
    /// </summary>
    public partial class VerifyCode : System.Web.UI.Page
    {
        private const ResetAccountType Audience = ResetAccountType.Admin;

        private string ResetEmail
        {
            get { return AuthHelper.GetResetEmail(Session); }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            string email = ResetEmail;

            // Reachable only part-way through a real reset. The check is against
            // the database, not a session flag, so a token that has expired or
            // been spent in another tab closes this page too.
            if (string.IsNullOrWhiteSpace(email) ||
                !PasswordResetService.HasLiveRequest(email, Audience))
            {
                Response.Redirect("~/Admin/ForgotPassword.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            ShowResendState();
        }

        protected void btnVerifyCode_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            string email = ResetEmail;
            if (string.IsNullOrWhiteSpace(email))
            {
                Response.Redirect("~/Admin/ForgotPassword.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            string code = string.Concat(
                txtCode1.Text.Trim(), txtCode2.Text.Trim(), txtCode3.Text.Trim(),
                txtCode4.Text.Trim(), txtCode5.Text.Trim(), txtCode6.Text.Trim());

            ResetOutcome outcome = PasswordResetService.VerifyOtp(email, code, Audience);

            if (!outcome.Success)
            {
                lblCodeError.Text = Server.HtmlEncode(outcome.Message);
                lblCodeError.Visible = true;
                ClearCodeBoxes();
                ShowResendState();
                return;
            }

            Response.Redirect("~/Admin/ResetPassword.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        /// <summary>
        /// Sends a replacement code. The previous one stops working the moment
        /// this succeeds - the service retires it in the same transaction that
        /// issues the new one.
        /// </summary>
        protected void btnResendCode_Click(object sender, EventArgs e)
        {
            string email = ResetEmail;
            if (string.IsNullOrWhiteSpace(email))
            {
                Response.Redirect("~/Admin/ForgotPassword.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            ResetOutcome outcome = PasswordResetService.RequestOtp(email, Audience, true);

            lblCodeError.Text = Server.HtmlEncode(outcome.Message);
            lblCodeError.Visible = true;

            if (outcome.Success)
            {
                ClearCodeBoxes();
            }

            ShowResendState(outcome.SecondsUntilResend);
        }

        private void ClearCodeBoxes()
        {
            txtCode1.Text = string.Empty;
            txtCode2.Text = string.Empty;
            txtCode3.Text = string.Empty;
            txtCode4.Text = string.Empty;
            txtCode5.Text = string.Empty;
            txtCode6.Text = string.Empty;
        }

        /// <summary>
        /// Renders the real remaining cooldown, read from the database, and
        /// disables the button while it runs. The server enforces the rule either
        /// way; this only keeps the page honest about it.
        /// </summary>
        private void ShowResendState(int knownRemaining = -1)
        {
            string email = ResetEmail;

            int remaining = knownRemaining >= 0
                ? knownRemaining
                : (string.IsNullOrWhiteSpace(email)
                    ? 0
                    : PasswordResetService.SecondsUntilResendAllowed(email, Audience));

            btnResendCode.Enabled = remaining <= 0;

            litResendHint.Text = string.Format(
                CultureInfo.InvariantCulture,
                "<span id=\"resendHint\" class=\"av-resend-hint\" data-wait=\"{0}\">{1}</span>",
                remaining,
                remaining > 0
                    ? string.Format(CultureInfo.InvariantCulture, "(00:{0:00})", remaining)
                    : string.Empty);
        }
    }
}
