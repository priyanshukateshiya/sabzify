using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace sabzify
{
    public partial class SavedAddresses : Page
    {
        // The member card and the account nav that used these five values are
        // AccountSidebar.ascx now, and it asks AuthHelper itself, so this page
        // no longer has a consumer for them. Removed rather than left as dead
        // properties - Profile.aspx and TrackOrder.aspx keep theirs, because
        // their own markup still paints an avatar outside the sidebar.

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireAuth(this);

            if (!IsPostBack)
            {
                BindAddresses();
            }
        }

        private void BindAddresses()
        {
            List<Address> addresses = AddressRepository.GetForUser(AuthHelper.GetCurrentUserId(Session));

            rptAddresses.DataSource = addresses;
            rptAddresses.DataBind();

            bool any = addresses.Count > 0;
            saGrid.Visible = any;
            saEmpty.Attributes["class"] = any ? "sa-empty" : "sa-empty is-shown";
        }

        protected void rptAddresses_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            int userId = AuthHelper.GetCurrentUserId(Session);
            int addressId;

            if (userId <= 0 ||
                !int.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture),
                              out addressId))
            {
                return;
            }

            // Every repository call below takes the UserId as well as the
            // AddressId and includes both in its WHERE clause, so a posted
            // CommandArgument naming another customer's address matches nothing.
            if (string.Equals(e.CommandName, "DeleteAddress", StringComparison.Ordinal))
            {
                if (AddressRepository.Delete(userId, addressId))
                {
                    ShowMessage("Address removed.", true);
                }
                else
                {
                    ShowMessage("That address could not be removed.", false);
                }
            }
            else if (string.Equals(e.CommandName, "SetDefault", StringComparison.Ordinal))
            {
                if (AddressRepository.SetDefault(userId, addressId))
                {
                    ShowMessage("Default delivery address updated.", true);
                }
                else
                {
                    ShowMessage("That address could not be set as default.", false);
                }
            }

            BindAddresses();
        }

        /// <summary>
        /// The icon for Home / Office / Other. The markup used to hardcode one
        /// per card, which only worked because there were exactly two cards.
        /// </summary>
        protected string AddressTypeIcon(object addressType)
        {
            string type = Convert.ToString(addressType, CultureInfo.InvariantCulture).Trim();

            string path;
            if (string.Equals(type, "Office", StringComparison.OrdinalIgnoreCase))
            {
                path = "M9 3h6a1 1 0 0 1 1 1v2h4a1 1 0 0 1 1 1v13H3V7a1 1 0 0 1 1-1h4V4a1 1 0 0 1 1-1zm1 2v1h4V5z";
            }
            else if (string.Equals(type, "Other", StringComparison.OrdinalIgnoreCase))
            {
                path = "M12 2a7 7 0 0 0-7 7c0 5.2 7 13 7 13s7-7.8 7-13a7 7 0 0 0-7-7zm0 9.5A2.5 2.5 0 1 1 12 6.5a2.5 2.5 0 0 1 0 5z";
            }
            else
            {
                path = "M12 3 3 10.5V21h6v-6h6v6h6V10.5z";
            }

            return "<svg viewBox=\"0 0 24 24\" aria-hidden=\"true\"><path d=\"" + path + "\" /></svg>";
        }

        private void ShowMessage(string message, bool success)
        {
            lblAddressMessage.Text = Server.HtmlEncode(message);
            lblAddressMessage.Visible = true;
            lblAddressMessage.CssClass = success ? "sa-message sa-message--ok" : "sa-message sa-message--err";
        }
    }
}
