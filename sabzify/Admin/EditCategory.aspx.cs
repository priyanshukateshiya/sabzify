using System;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace sabzify.Admin
{
    public partial class EditCategory : Page
    {
        /// <summary>
        /// The category being edited. Captured on the first render and held in
        /// ViewState, so the save writes the row the form was built from.
        /// </summary>
        private int CategoryId
        {
            get
            {
                int id;
                return int.TryParse(Convert.ToString(ViewState["CategoryId"]), out id) ? id : 0;
            }
            set { ViewState["CategoryId"] = value; }
        }

        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireAdminAuth(this);

            if (IsPostBack)
            {
                return;
            }

            // Categories.aspx now links with ?id=. It used to pass ?name= scraped
            // out of the table cell, because there was no category store to hold
            // an id - and the description and status boxes were simply left at
            // their markup defaults, contradicting the row being edited.
            int requestedId;
            if (!int.TryParse(Request.QueryString["id"], out requestedId) || requestedId <= 0)
            {
                Response.Redirect("~/Admin/Categories.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            Category category = CategoryRepository.GetById(requestedId);
            if (category == null)
            {
                Response.Redirect("~/Admin/Categories.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            CategoryId = category.CategoryId;
            txtCategoryName.Text = category.Name;
            txtDescription.Text = category.Description;

            if (ddlStatus.Items.FindByValue(category.Status) != null)
            {
                ddlStatus.SelectedValue = category.Status;
            }
        }

        protected void cvCategoryName_ServerValidate(object source, ServerValidateEventArgs args)
        {
            string name = (txtCategoryName.Text ?? string.Empty).Trim();
            args.IsValid = name.Length == 0 || !CategoryRepository.NameExists(name, CategoryId);
        }

        protected void btnSaveCategory_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            if (CategoryId <= 0)
            {
                Response.Redirect("~/Admin/Categories.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            Category category = new Category
            {
                CategoryId = CategoryId,
                Name = txtCategoryName.Text.Trim(),
                Description = txtDescription.Text.Trim(),
                Status = ddlStatus.SelectedValue
            };

            if (!CategoryRepository.Update(category))
            {
                cvCategoryName.Text = "Those changes could not be saved. Please try again.";
                cvCategoryName.IsValid = false;
                return;
            }

            Response.Redirect("~/Admin/Categories.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
