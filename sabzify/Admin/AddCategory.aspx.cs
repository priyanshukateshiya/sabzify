using System;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace sabzify.Admin
{
    public partial class AddCategory : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireAdminAuth(this);
        }

        /// <summary>
        /// Rejects a name dbo.Categories already holds, which UQ_Categories_Name
        /// would otherwise refuse as an exception page.
        /// </summary>
        protected void cvCategoryName_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string name = (txtCategoryName.Text ?? string.Empty).Trim();
            args.IsValid = name.Length == 0 || !CategoryRepository.NameExists(name);
        }

        protected void btnSaveCategory_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            // This handler used to be a bare Response.Redirect - the three fields
            // the form validated were never read, let alone stored.
            Category category = new Category
            {
                Name = txtCategoryName.Text.Trim(),
                Description = txtDescription.Text.Trim(),
                Status = ddlStatus.SelectedValue
            };

            if (CategoryRepository.Insert(category) <= 0)
            {
                cvCategoryName.Text = "That category could not be saved. Please try again.";
                cvCategoryName.IsValid = false;
                return;
            }

            Response.Redirect("~/Admin/Categories.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
