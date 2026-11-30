using System;
using System.Web.UI;

namespace sabzify.Admin
{
    public partial class Login : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                if (AuthHelper.IsAdminLoggedIn(Session))
                {
                    Response.Redirect("~/Admin/Dashboard.aspx", true);
                }

                // Admin/ResetPassword.aspx redirects here after a successful
                // change, which otherwise landed on an ordinary login page with
                // no sign that anything had happened.
                if (Request.QueryString["reset"] == "1")
                {
                    lblError.Text = "Your password has been changed. Please sign in with it.";
                    lblError.ForeColor = System.Drawing.Color.FromArgb(0x2E, 0x7D, 0x32);
                    lblError.Visible = true;
                }
            }
        }

        protected void btnAdminLogin_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            string email = txtEmail.Text.Trim();
            string password = txtPassword.Text;

            if (AuthHelper.AdminLogin(email, password, Session))
            {
                string returnUrl = Request.QueryString["ReturnUrl"];
                if (!string.IsNullOrEmpty(returnUrl) &&
                    (returnUrl.StartsWith("/") || returnUrl.StartsWith("~/")) &&
                    !returnUrl.StartsWith("//"))
                {
                    Response.Redirect(returnUrl, true);
                }
                else
                {
                    Response.Redirect("~/Admin/Dashboard.aspx", true);
                }
            }
            else
            {
                // One message whether the address is unknown, the password is
                // wrong, or the account has been deactivated.
                lblError.Text = "Invalid admin email or password. Please check your credentials.";
                lblError.ForeColor = System.Drawing.Color.Empty;
                lblError.Visible = true;
            }
        }
    }
}
