using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace sabzify.Admin
{
    public partial class Users : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireAdminAuth(this);

            if (!IsPostBack)
            {
                BindUsers();
            }
        }

        private void BindUsers()
        {
            // Both filters are applied in SQL, parameterised, rather than loading
            // every account and filtering in memory.
            bool? isActive = null;
            switch (ddlStatus.SelectedValue)
            {
                case "active":
                    isActive = true;
                    break;
                case "blocked":
                    isActive = false;
                    break;
            }

            List<User> users = UserRepository.Search(txtSearch.Text.Trim(), isActive);

            rptUsers.DataSource = users;
            rptUsers.DataBind();

            phNoUsers.Visible = users.Count == 0;

            litCount.Text = users.Count == 1
                ? "Showing 1 user"
                : string.Format(CultureInfo.InvariantCulture, "Showing {0} users", users.Count);
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            BindUsers();
        }

        protected void rptUsers_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (!string.Equals(e.CommandName, "ToggleActive", StringComparison.Ordinal))
            {
                return;
            }

            int userId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture),
                              out userId))
            {
                return;
            }

            // The current state is read from the database rather than from the
            // rendered row, so a stale page cannot flip an account the wrong way.
            User user = UserRepository.GetById(userId);
            if (user != null)
            {
                UserRepository.SetActive(userId, !user.IsActive);
            }

            BindUsers();
        }
    }
}
