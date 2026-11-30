using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace sabzify.Admin
{
    public partial class Categories : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            // This page had no guard of its own at all - it relied entirely on
            // Admin.Master. Stated here too, so the page is safe on its own terms.
            AuthHelper.RequireAdminAuth(this);

            if (!IsPostBack)
            {
                BindCategories();
            }
        }

        private void BindCategories()
        {
            List<Category> categories = CategoryRepository.GetAll();

            rptCategories.DataSource = categories;
            rptCategories.DataBind();

            bool any = categories.Count > 0;
            catTableWrap.Visible = any;
            catEmpty.Visible = !any;
        }

        protected void rptCategories_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (!string.Equals(e.CommandName, "DeleteCategory", StringComparison.Ordinal))
            {
                return;
            }

            int categoryId;
            if (!int.TryParse(Convert.ToString(e.CommandArgument, CultureInfo.InvariantCulture),
                              out categoryId))
            {
                return;
            }

            // dbo.Products.CategoryId is a non-cascading foreign key, so deleting
            // a category that still has products would fail at the constraint and
            // surface as a yellow screen. The repository checks first, inside the
            // same transaction as the delete, and reports why instead.
            string error;
            if (CategoryRepository.TryDelete(categoryId, out error))
            {
                ShowMessage("Category deleted.", true);
            }
            else
            {
                ShowMessage(error ?? "That category could not be deleted.", false);
            }

            BindCategories();
        }

        private void ShowMessage(string message, bool success)
        {
            lblCategoryMessage.Text = Server.HtmlEncode(message);
            lblCategoryMessage.Visible = true;
            lblCategoryMessage.CssClass = success
                ? "cat-message cat-message--ok"
                : "cat-message cat-message--err";
        }
    }
}
