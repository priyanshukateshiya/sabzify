using System;
using System.Web.UI;

namespace sabzify
{
    public partial class Login : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (!IsPostBack)
            {
                // If user is already authenticated in this session, take them to Home
                if (AuthHelper.IsLoggedIn(Session))
                {
                    Response.Redirect("~/Home.aspx", true);
                }

                // Register.aspx redirects here after creating the account. Without
                // this the page looked identical to an ordinary visit, so a
                // successful registration gave no confirmation at all.
                if (Request.QueryString["registered"] == "1")
                {
                    litError.Text = "Your account has been created. Please sign in.";
                    pnlError.CssClass = "auth-alert auth-alert--success";
                    pnlError.Visible = true;
                }

                txtEmail.Focus();
            }
        }

        protected void btnLogin_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            string email = txtEmail.Text.Trim();
            string password = txtPassword.Text;

            if (AuthHelper.Login(email, password, Session))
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
                    Response.Redirect("~/Home.aspx", true);
                }
            }
            else
            {
                // Deliberately one message for an unknown address, a wrong
                // password and a blocked account: telling them apart would let
                // this page be used to discover which addresses are registered.
                litError.Text = "Invalid email or password. Please check your credentials.";
                pnlError.CssClass = "auth-alert";
                pnlError.Visible = true;
                // The password box is always cleared on a failed post back, so put the
                // caret there instead of making the user click it.
                txtPassword.Focus();
            }
        }
    }
}
