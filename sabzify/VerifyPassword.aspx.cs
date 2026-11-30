using System;
using System.Globalization;
using System.Web.UI;

namespace sabzify
{
    /// <summary>
    /// Step 2 of the customer password reset. The code and the new password are
    /// collected on this one page, so verifying the OTP and writing the password
    /// happen in a single database transaction - there is no window in which the
    /// code has been accepted but the password has not changed.
    /// </summary>
    public partial class VerifyPassword : Page
    {
        private const ResetAccountType Audience = ResetAccountType.User;

        /// <summary>
        /// The secret from an emailed reset link, or null when the visitor is on
        /// the older code-entry path.
        ///
        /// Read from the query string on every request, including postbacks: the
        /// form posts back to this same url, so the value survives without being
        /// put into ViewState where it would be echoed into the page source.
        ///
        /// It is only a candidate. Nothing is trusted until
        /// PasswordResetService has hashed it against the stored salt and found
        /// the matching live token, server-side.
        /// </summary>
        private string LinkToken
        {
            get
            {
                string token = Request.QueryString["t"];
                return string.IsNullOrWhiteSpace(token) ? null : token.Trim();
            }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            // Site.Master's hidden search button is the first submit control in the
            // form, so Enter in any field on this page posted back through it - this
            // page's validators never ran and btnVerifyPassword_Click never fired.
            Form.DefaultButton = btnVerifyPassword.UniqueID;

            bool fromLink = LinkToken != null;

            if (!IsPostBack)
            {
                // The address comes from this browser's own session where possible.
                // The query string is only a fallback for a fresh tab, and it
                // cannot be used to attack another account: without the secret -
                // the 6-digit code, or the token in the link - nothing can change.
                string email = AuthHelper.GetResetEmail(Session);
                if (string.IsNullOrWhiteSpace(email))
                {
                    // "e" is what the emailed link uses; "email" is the older name.
                    email = Request.QueryString["e"] ?? Request.QueryString["email"];
                }

                if (!string.IsNullOrWhiteSpace(email))
                {
                    txtEmail.Text = email.Trim();
                }
            }

            if (fromLink)
            {
                // No code to type and nothing to resend from here - the link is the
                // secret. Validators on a hidden box would block the post, so they
                // come off with it.
                phCodeField.Visible = false;
                rfvCode.Enabled = false;
                revCode.Enabled = false;
                return;
            }

            ShowResendState();
        }

        protected void btnVerifyPassword_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            string email = txtEmail.Text.Trim();
            string newPassword = txtNewPassword.Text;

            // The secret is whichever one this visitor actually has: the token
            // from the emailed link, or the code they typed. Both are checked the
            // same way against the stored salted hash.
            string secret = LinkToken ?? txtCode.Text.Trim();

            // One call, one transaction: the secret is checked (existence, expiry,
            // single use, attempt count) and the password written together, or
            // neither happens.
            ResetOutcome outcome =
                PasswordResetService.VerifyOtpAndResetPassword(email, secret, newPassword, Audience);

            if (!outcome.Success)
            {
                lblError.CssClass = "auth-alert auth-alert--error";
                lblError.Text = Server.HtmlEncode(LinkToken != null
                    ? "That reset link is not valid, or it has expired. Please request a new one."
                    : outcome.Message);
                lblError.Visible = true;

                if (LinkToken == null)
                {
                    ShowResendState();
                }
                return;
            }

            AuthHelper.ClearResetRequest(Session);
            pnlForm.Visible = false;
            pnlSuccess.Visible = true;
            lblError.Visible = false;
        }

        /// <summary>
        /// Asks for a replacement OTP. Needs only the address, so it does not run
        /// the page validators - the code and password boxes are legitimately
        /// empty at this point.
        /// </summary>
        protected void btnResendCode_Click(object sender, EventArgs e)
        {
            string email = txtEmail.Text.Trim();

            if (string.IsNullOrWhiteSpace(email))
            {
                lblError.Text = "Enter your email address first.";
                lblError.Visible = true;
                return;
            }

            ResetOutcome outcome = PasswordResetService.RequestOtp(email, Audience, true);

            lblError.Text = Server.HtmlEncode(outcome.Message);
            lblError.Visible = true;
            lblError.CssClass = outcome.Success
                ? "auth-alert auth-alert--success"
                : "auth-alert auth-alert--error";

            if (outcome.Success)
            {
                AuthHelper.SetResetEmail(Session, email);
                // The previous code is dead now, so clear the box rather than
                // leave a value that can no longer work.
                txtCode.Text = string.Empty;
            }

            ShowResendState(outcome.SecondsUntilResend);
        }

        /// <summary>
        /// Puts the remaining cooldown on the page. Read back from the database
        /// on every request, so a reload shows the real time left instead of
        /// restarting a client-side timer - and so the button state always
        /// matches what the server would actually allow.
        /// </summary>
        private void ShowResendState(int knownRemaining = -1)
        {
            string email = (txtEmail.Text ?? string.Empty).Trim();

            int remaining = knownRemaining >= 0
                ? knownRemaining
                : (string.IsNullOrWhiteSpace(email)
                    ? 0
                    : PasswordResetService.SecondsUntilResendAllowed(email, Audience));

            btnResendCode.Enabled = remaining <= 0;

            litResendHint.Text = string.Format(
                CultureInfo.InvariantCulture,
                "<span id=\"resendHint\" class=\"auth-resend-hint\" data-wait=\"{0}\">{1}</span>",
                remaining,
                remaining > 0
                    ? "You can ask for another code in " + remaining + "s"
                    : string.Empty);
        }
    }
}
