using System;
using System.IO;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace sabzify.Admin
{
    public partial class AddProduct : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireAdminAuth(this);

            if (!IsPostBack)
            {
                BindCategories();
            }
        }

        /// <summary>
        /// Fills the category dropdown from dbo.Categories. The list was four
        /// hardcoded ListItems that did not match EditProduct's six.
        /// </summary>
        private void BindCategories()
        {
            ddlCategory.DataSource = CategoryRepository.GetActive();
            ddlCategory.DataBind();
            ddlCategory.Items.Insert(0, new ListItem("Select Category", string.Empty));
        }

        protected void btnSaveProduct_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            decimal price = 0;
            decimal.TryParse(txtPrice.Text.Trim(), out price);

            int stock = 0;
            int.TryParse(txtStock.Text.Trim(), out stock);

            string imagePath = "Content/Images/tomato.png";
            if (fuImage.HasFile)
            {
                // Only image extensions are accepted, and the stored name is built from the
                // posted one rather than trusted, so nothing executable can be written under
                // the application directory.
                string ext = Path.GetExtension(fuImage.FileName).ToLowerInvariant();
                if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".gif" && ext != ".webp")
                {
                    cvImage.Text = "Upload a .jpg, .png, .gif or .webp image";
                    cvImage.IsValid = false;
                    return;
                }

                var posted = fuImage.PostedFile;
                if (posted == null || posted.ContentLength == 0 || posted.ContentLength > 2 * 1024 * 1024)
                {
                    cvImage.Text = "Choose an image of 2 MB or smaller";
                    cvImage.IsValid = false;
                    return;
                }

                string folder = Server.MapPath("~/Content/Images");
                string fileName = UniqueImageName(folder,
                    SafeImageName(Path.GetFileNameWithoutExtension(fuImage.FileName)) + ext);
                try
                {
                    string savePath = Path.Combine(folder, fileName);
                    fuImage.SaveAs(savePath);
                    imagePath = "Content/Images/" + fileName;
                }
                catch
                {
                    // Never fall back to another product's photo silently - say so instead.
                    cvImage.Text = "The image could not be saved - try another file";
                    cvImage.IsValid = false;
                    return;
                }
            }

            int categoryId;
            if (!int.TryParse(ddlCategory.SelectedValue, out categoryId) || categoryId <= 0)
            {
                // rfvCategory covers the empty selection, but the posted value is
                // re-checked here rather than trusted: a crafted post could name
                // a category that does not exist, and FK_Products_Categories
                // would then fail as an exception page.
                cvImage.Text = "Select a valid category";
                cvImage.IsValid = false;
                return;
            }

            var newProduct = new Product
            {
                Name = txtProductName.Text.Trim(),
                Description = txtDescription.Text.Trim(),
                CategoryId = categoryId,
                Price = price,
                Unit = ddlUnit.SelectedValue,
                StockQuantity = stock,
                ImageUrl = imagePath,
                Status = rbStatusActive.Checked ? "Active" : "Inactive",
                IsOrganic = chkOrganic.Checked,
                // Not business data chosen here: the schema's own default for a
                // product nobody has ranked yet.
                Popularity = 80
            };

            // Writes a row to dbo.Products. This used to add to a
            // ConcurrentDictionary that was rebuilt from hardcoded seed data on
            // the next app-pool recycle, so every product an admin added vanished.
            ProductRepository.AddProduct(newProduct);

            if (newProduct.Id <= 0)
            {
                cvImage.Text = "The product could not be saved - please try again";
                cvImage.IsValid = false;
                return;
            }

            Response.Redirect("~/Admin/Products.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        /// <summary>
        /// A name under Content/Images that nothing else is using.
        ///
        /// SaveAs overwrites, so two products uploading a photo that happened to
        /// be called the same thing - "tomato.png" - wrote to one file and the
        /// second silently replaced the first product's picture. Verified: two
        /// uploads of "shared-name.png" left both products pointing at one file.
        /// </summary>
        private static string UniqueImageName(string folder, string fileName)
        {
            string baseName = Path.GetFileNameWithoutExtension(fileName);
            string extension = Path.GetExtension(fileName);
            string candidate = fileName;

            // Bounded: never spin if the folder is somehow saturated.
            for (int n = 1; n <= 1000 && File.Exists(Path.Combine(folder, candidate)); n++)
            {
                candidate = baseName + "-" + n + extension;
            }

            return candidate;
        }

        // Keeps the posted file name recognisable but limits it to characters that are safe
        // in a URL and accepted by EditProduct's image-path validator.
        private static string SafeImageName(string rawName)
        {
            string source = rawName ?? string.Empty;
            char[] buffer = new char[Math.Min(source.Length, 60)];
            int length = 0;
            foreach (char c in source)
            {
                if (length == buffer.Length)
                {
                    break;
                }

                bool safe = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') ||
                            (c >= '0' && c <= '9') || c == '-' || c == '_';
                buffer[length] = safe ? c : '_';
                length++;
            }

            string cleaned = new string(buffer, 0, length).Trim('_');
            return cleaned.Length == 0 ? "product" : cleaned;
        }
    }
}
