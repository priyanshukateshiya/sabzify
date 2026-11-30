using System;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace sabzify.Admin
{
    public partial class AddUser : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireAdminAuth(this);
        }

        /// <summary>
        /// Duplicate check against dbo.Users, mirroring the public registration
        /// form. Built from the same fallback address the handler uses, so the
        /// check and the insert cannot test different things.
        /// </summary>
        protected void cvDuplicateEmail_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string email = ResolveEmail();
            args.IsValid = email.Length == 0 || !UserRepository.EmailExists(email);
        }

        protected void btnCreateUser_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            string fullName = txtFullName.Text.Trim();
            string mobile = CanonicalMobile();
            string password = txtPassword.Text;
            string street = txtStreet.Text.Trim();
            string city = txtCity.Text.Trim();
            string state = txtState.Text.Trim();
            string pincode = txtPincode.Text.Trim();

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
                Email = ResolveEmail(),
                Mobile = mobile,
                Address = street,
                City = city,
                State = state,
                Pincode = pincode,
                IsActive = chkStatus.Checked
            };

            // Session is null: an administrator creating an account must not be
            // signed in as the customer they just created.
            if (!AuthHelper.Register(newUser, password, null))
            {
                cvDuplicateEmail.IsValid = false;
                return;
            }

            Response.Redirect("~/Admin/Users.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        /// <summary>
        /// The address the account will be created under. Email is optional on
        /// this form, so a synthetic one is derived from the mobile number - the
        /// behaviour the page already had, kept in one place now that both the
        /// validator and the handler need it.
        /// </summary>
        private string ResolveEmail()
        {
            string email = txtEmail.Text.Trim();
            if (email.Length > 0)
            {
                return email;
            }

            string mobile = CanonicalMobile();
            return mobile.Length == 0 ? string.Empty : mobile + "@sabzify.com";
        }

        /// <summary>
        /// revMobile accepts a space or hyphen, so the number is reduced to its
        /// ten digits before it is stored or used to build the fallback address.
        /// </summary>
        private string CanonicalMobile()
        {
            return new string((txtMobile.Text ?? string.Empty).Where(char.IsDigit).ToArray());
        }
    }
}
