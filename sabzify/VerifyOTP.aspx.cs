using System;
using System.Globalization;
using System.Web.UI;

namespace sabzify
{
    /// <summary>
    /// The standalone OTP page.
    ///
    /// It used to accept any six digits and send the visitor to Home: btnVerify_Click
    /// was one Response.Redirect and the boxes were read by nobody. It now checks the
    /// code against dbo.PasswordResetTokens like every other step, and goes on to the
    /// reset form only when the database accepts it.
    /// </summary>
    public partial class VerifyOTP : System.Web.UI.Page
    {
        private const ResetAccountType Audience = ResetAccountType.User;

        private string ResetEmail
        {
            get { return AuthHelper.GetResetEmail(Session); }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            // Site.Master's hidden search button is the first submit control in the
            // form, so Enter in any field on this page posted back through it - this
            // page's validators never ran and btnVerify_Click never fired.
            Form.DefaultButton = btnVerify.UniqueID;

            string email = ResetEmail;

            // Only reachable part-way through a real reset.
            if (string.IsNullOrWhiteSpace(email) ||
                !PasswordResetService.HasLiveRequest(email, Audience))
            {
                Response.Redirect("~/ForgotPassword.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            ShowResendState();
        }

        protected void btnVerify_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            string email = ResetEmail;
            if (string.IsNullOrWhiteSpace(email))
            {
                Response.Redirect("~/ForgotPassword.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            ResetOutcome outcome = PasswordResetService.VerifyOtp(email, CollectCode(), Audience);

            if (!outcome.Success)
            {
                lblError.Text = Server.HtmlEncode(outcome.Message);
                lblError.Visible = true;
                ShowResendState();
                return;
            }

            // Verified. VerifyPassword.aspx collects the new password; it asks the
            // database again rather than trusting this redirect.
            Response.Redirect(
                "~/VerifyPassword.aspx?email=" + Server.UrlEncode(email), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        protected void btnResendCode_Click(object sender, EventArgs e)
        {
            string email = ResetEmail;
            if (string.IsNullOrWhiteSpace(email))
            {
                Response.Redirect("~/ForgotPassword.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            ResetOutcome outcome = PasswordResetService.RequestOtp(email, Audience, true);

            lblError.Text = Server.HtmlEncode(outcome.Message);
            lblError.Visible = true;

            ShowResendState(outcome.SecondsUntilResend);
        }

        private string CollectCode()
        {
            return string.Concat(
                txtOtp1.Text.Trim(), txtOtp2.Text.Trim(), txtOtp3.Text.Trim(),
                txtOtp4.Text.Trim(), txtOtp5.Text.Trim(), txtOtp6.Text.Trim());
        }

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
                "<span id=\"resendHint\" data-wait=\"{0}\">{1}</span>",
                remaining,
                remaining > 0
                    ? string.Format(CultureInfo.InvariantCulture, "(00:{0:00})", remaining)
                    : string.Empty);
        }
    }
}
