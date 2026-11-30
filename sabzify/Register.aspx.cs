using System;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace sabzify
{
    public partial class Register : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            // Site.Master's hidden search button is the first submit control in the
            // form, so Enter in any field on this page posted back through it - this
            // page's validators never ran and btnRegister_Click never fired.
            Form.DefaultButton = btnRegister.UniqueID;

            if (!IsPostBack)
            {
                if (AuthHelper.IsLoggedIn(Session))
                {
                    Response.Redirect("~/Home.aspx", true);
                }
            }
        }

        /// <summary>
        /// Server-side duplicate check against dbo.Users. The client cannot be
        /// trusted to have run it, and the UNIQUE constraint on Email would
        /// otherwise surface as an exception page rather than a message.
        /// </summary>
        protected void cvEmailAvailable_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string email = (txtEmail.Text ?? string.Empty).Trim();
            args.IsValid = email.Length == 0 || !UserRepository.EmailExists(email);
        }

        protected void btnRegister_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            string fullName = txtFullName.Text.Trim();
            string email = txtEmail.Text.Trim();
            string mobile = txtMobile.Text.Trim();
            string password = txtPassword.Text;
            string address = txtAddress.Text.Trim();
            string city = txtCity.Text.Trim();
            string state = txtState.Text.Trim();

            string firstName = fullName;
            string lastName = "";
            int spaceIdx = fullName.IndexOf(' ');
            if (spaceIdx > 0)
            {
                firstName = fullName.Substring(0, spaceIdx).Trim();
                lastName = fullName.Substring(spaceIdx + 1).Trim();
            }

            var newUser = new User
            {
                FullName = fullName,
                FirstName = firstName,
                LastName = lastName,
                Email = email,
                Mobile = mobile,
                Address = address,
                City = city,
                State = state,
                IsActive = true
            };

            // The password travels as its own argument and is hashed inside the
            // repository - it is never held on the User object and never reaches
            // Session.
            if (AuthHelper.Register(newUser, password, null))
            {
                Response.Redirect("~/Login.aspx?registered=1", true);
            }
            else
            {
                lblError.Text = "An account with this email already exists. Please login or use a different email.";
                lblError.Visible = true;
            }
        }
    }
}
