using System;
using System.Linq;
using System.Web.UI;

namespace sabzify
{
    /// <summary>
    /// Add or edit a delivery address.
    ///
    /// btnSave_Click used to be two lines - check Page.IsValid, then redirect -
    /// so eleven validated fields were collected and thrown away on every save.
    /// With ?id= it now edits an existing row instead, which is what the Edit
    /// link on SavedAddresses.aspx had no page to go to before.
    /// </summary>
    public partial class AddAddress : Page
    {
        /// <summary>
        /// The address being edited, or 0 when adding. Held in ViewState rather
        /// than re-read from the query string on postback, so the row that is
        /// saved is the one the form was rendered from.
        /// </summary>
        private int EditingAddressId
        {
            get
            {
                int id;
                return int.TryParse(Convert.ToString(ViewState["AddressId"]), out id) ? id : 0;
            }
            set { ViewState["AddressId"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            // Site.Master's hidden search button is the first submit control in the
            // form, so Enter in any field on this page posted back through it - this
            // page's validators never ran and btnSave_Click never fired.
            Form.DefaultButton = btnSave.UniqueID;

            AuthHelper.RequireAuth(this);

            if (!IsPostBack)
            {
                LoadForEdit();
            }
        }

        private void LoadForEdit()
        {
            int requestedId;
            if (!int.TryParse(Request.QueryString["id"], out requestedId) || requestedId <= 0)
            {
                return;
            }

            // Fetched with the owner's id, so ?id= naming someone else's address
            // simply finds nothing and the page stays in "add" mode.
            Address address = AddressRepository.GetForUser(AuthHelper.GetCurrentUserId(Session),
                                                           requestedId);
            if (address == null)
            {
                return;
            }

            EditingAddressId = address.AddressId;

            txtFullName.Text = address.FullName;
            txtPhone.Text = address.Phone;
            txtBuilding.Text = address.Building;
            txtArea.Text = address.Area;
            txtLandmark.Text = address.Landmark;
            txtPincode.Text = address.Pincode;
            txtCity.Text = address.City;
            chkDefault.Checked = address.IsDefault;

            if (!string.IsNullOrWhiteSpace(address.CountryCode) &&
                ddlCode.Items.FindByValue(address.CountryCode) != null)
            {
                ddlCode.SelectedValue = address.CountryCode;
            }

            if (!string.IsNullOrWhiteSpace(address.State) &&
                ddlState.Items.FindByValue(address.State) != null)
            {
                ddlState.SelectedValue = address.State;
            }

            rbOffice.Checked = string.Equals(address.AddressType, "Office", StringComparison.OrdinalIgnoreCase);
            rbOther.Checked = string.Equals(address.AddressType, "Other", StringComparison.OrdinalIgnoreCase);
            rbHome.Checked = !rbOffice.Checked && !rbOther.Checked;

            btnSave.Text = "Save Changes";
        }

        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            int userId = AuthHelper.GetCurrentUserId(Session);
            if (userId <= 0)
            {
                Response.Redirect("~/Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            Address address = new Address
            {
                AddressId = EditingAddressId,
                UserId = userId,
                FullName = txtFullName.Text.Trim(),
                CountryCode = ddlCode.SelectedValue,
                // The box accepts 10 digits but a pasted number may carry spaces.
                Phone = new string(txtPhone.Text.Where(char.IsDigit).ToArray()),
                Building = txtBuilding.Text.Trim(),
                Area = txtArea.Text.Trim(),
                Landmark = txtLandmark.Text.Trim(),
                City = txtCity.Text.Trim(),
                State = ddlState.SelectedValue,
                Pincode = txtPincode.Text.Trim(),
                AddressType = SelectedAddressType(),
                IsDefault = chkDefault.Checked
            };

            bool saved = EditingAddressId > 0
                ? AddressRepository.Update(address)
                : AddressRepository.Insert(address) > 0;

            if (!saved)
            {
                cvSave.Text = "That address could not be saved. Please check the details and try again.";
                cvSave.IsValid = false;
                return;
            }

            Response.Redirect("~/SavedAddresses.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        /// <summary>
        /// The chosen radio, as one of the three literals CK_Addresses_Type
        /// allows. The three RadioButtons share a GroupName, so at most one is
        /// checked.
        /// </summary>
        private string SelectedAddressType()
        {
            if (rbOffice.Checked)
            {
                return "Office";
            }

            return rbOther.Checked ? "Other" : "Home";
        }
    }
}
