using System;
using System.IO;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace sabzify.Admin
{
    public partial class EditProduct : Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireAdminAuth(this);

            if (!IsPostBack)
            {
                // Filled from dbo.Categories before the product is loaded, so the
                // SelectedValue assignment below has something to match against.
                BindCategories();

                // Resolve the id once and remember it, so btnSaveProduct_Click updates exactly
                // the record this form rendered - a bad or unknown ?id no longer loads product 1
                // and then saves nothing.
                int prodId;
                if (!int.TryParse(Request.QueryString["id"], out prodId) || prodId <= 0 ||
                    ProductRepository.GetById(prodId) == null)
                {
                    // Do NOT fall back to product 1. It used to, which meant
                    // /Admin/EditProduct?id=999999 quietly rendered a real
                    // product's details and saving the form overwrote that
                    // product - a typo in the address bar silently repriced an
                    // unrelated item. Send the administrator back to the list.
                    Response.Redirect("~/Admin/Products.aspx?notfound=1", false);
                    Context.ApplicationInstance.CompleteRequest();
                    return;
                }

                ViewState["ProdId"] = prodId;

                var product = ProductRepository.GetById(prodId);
                if (product != null)
                {
                    litProductName.Text = Server.HtmlEncode(product.Name);
                    txtProductName.Text = product.Name;
                    txtDescription.Text = product.Description;
                    txtPrice.Text = product.Price.ToString("0.##");

                    string unitVal = (product.Unit ?? string.Empty).Trim();
                    if (string.Equals(unitVal, "GM", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(unitVal, "g", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(unitVal, "gram", StringComparison.OrdinalIgnoreCase) ||
                        string.Equals(unitVal, "grams", StringComparison.OrdinalIgnoreCase))
                    {
                        ddlUnit.SelectedValue = "GM";
                    }
                    else
                    {
                        ddlUnit.SelectedValue = "KG";
                    }

                    txtStock.Text = product.StockQuantity.ToString();

                    // Matched on CategoryId now. It used to match on the category
                    // NAME against a hardcoded list, so a product in a category
                    // this dropdown did not happen to list silently kept whatever
                    // was selected first - and saving then moved the product.
                    string categoryValue = product.CategoryId.ToString(
                        System.Globalization.CultureInfo.InvariantCulture);

                    // BindCategories lists only Active categories, so a product sitting
                    // in a deactivated one has nothing here to match. The selection then
                    // stayed on whatever rendered first and saving the form - even after
                    // editing only the price - silently moved the product into it. Add
                    // the product's own category so it can stay selected.
                    if (ddlCategory.Items.FindByValue(categoryValue) == null)
                    {
                        Category current = CategoryRepository.GetById(product.CategoryId);
                        if (current != null)
                        {
                            ddlCategory.Items.Insert(0,
                                new ListItem(current.Name + " (inactive)", categoryValue));
                        }
                    }

                    if (ddlCategory.Items.FindByValue(categoryValue) != null)
                    {
                        ddlCategory.SelectedValue = categoryValue;
                    }

                    txtImageUrl.Text = product.ImageUrl;
                    imgPreview.ImageUrl = ResolveUrl("~/" + product.ImageUrl);

                    bool isActive = string.Equals(product.Status, "Active", StringComparison.OrdinalIgnoreCase);
                    rbStatusActive.Checked = isActive;
                    rbStatusDraft.Checked = !isActive;
                }
            }
        }

        protected void btnSaveProduct_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            // No "?? 1" here either: a post whose ViewState carries no product id
            // must fail, not silently edit the first product in the catalogue.
            object remembered = ViewState["ProdId"];
            int prodId;
            if (remembered == null || !int.TryParse(remembered.ToString(), out prodId) || prodId <= 0)
            {
                cvSaveError.IsValid = false;
                return;
            }

            var product = ProductRepository.GetById(prodId);
            if (product == null)
            {
                cvSaveError.IsValid = false;
                return;
            }

            // The photo is resolved into a local first. ProductRepository.GetById hands back the
            // stored instance, so writing to it before the upload is accepted would leave a
            // half-applied edit behind an error message.
            string imageUrl = product.ImageUrl;
            if (fuProductImage.HasFile)
            {
                // Only image extensions are accepted, and the stored name is built from the
                // posted one rather than trusted, so nothing executable can be written under
                // the application directory.
                string ext = Path.GetExtension(fuProductImage.FileName).ToLowerInvariant();
                if (ext != ".jpg" && ext != ".jpeg" && ext != ".png" && ext != ".gif" && ext != ".webp")
                {
                    cvImage.Text = "Upload a .jpg, .png, .gif or .webp image";
                    cvImage.IsValid = false;
                    return;
                }

                var posted = fuProductImage.PostedFile;
                if (posted == null || posted.ContentLength == 0 || posted.ContentLength > 2 * 1024 * 1024)
                {
                    cvImage.Text = "Choose an image of 2 MB or smaller";
                    cvImage.IsValid = false;
                    return;
                }

                string folder = Server.MapPath("~/Content/Images");
                string fileName = UniqueImageName(folder,
                    SafeImageName(Path.GetFileNameWithoutExtension(fuProductImage.FileName)) + ext);
                try
                {
                    string savePath = Path.Combine(folder, fileName);
                    fuProductImage.SaveAs(savePath);
                    imageUrl = "Content/Images/" + fileName;
                }
                catch
                {
                    // Never keep the old photo silently - say the upload failed instead.
                    cvImage.Text = "The image could not be saved - try another file";
                    cvImage.IsValid = false;
                    return;
                }
            }
            else if (!string.IsNullOrWhiteSpace(txtImageUrl.Text))
            {
                imageUrl = txtImageUrl.Text.Trim();
            }

            product.Name = txtProductName.Text.Trim();
            product.Description = txtDescription.Text.Trim();

            if (decimal.TryParse(txtPrice.Text.Trim(), out decimal price))
            {
                product.Price = price;
            }

            product.Unit = ddlUnit.SelectedValue;

            if (int.TryParse(txtStock.Text.Trim(), out int stock))
            {
                product.StockQuantity = stock;
            }

            int categoryId;
            if (!int.TryParse(ddlCategory.SelectedValue, out categoryId) || categoryId <= 0)
            {
                // Re-checked rather than trusted: a crafted post naming a category
                // that does not exist would otherwise fail at
                // FK_Products_Categories as an exception page.
                cvSaveError.IsValid = false;
                return;
            }

            product.CategoryId = categoryId;
            product.Status = rbStatusActive.Checked ? "Active" : "Inactive";
            product.ImageUrl = imageUrl;

            // Writes to dbo.Products. The object used to be the shared dictionary
            // entry, so this assignment WAS the save - and it was lost on the next
            // app-pool recycle.
            if (!ProductRepository.UpdateProduct(product))
            {
                cvSaveError.IsValid = false;
                return;
            }

            Response.Redirect("~/Admin/Products.aspx", false);
            Context.ApplicationInstance.CompleteRequest();
        }

        /// <summary>
        /// Fills the category dropdown from dbo.Categories. The list was six
        /// hardcoded ListItems, two of which ("Organic", "Seasonal") matched no
        /// category any product was in.
        /// </summary>
        private void BindCategories()
        {
            ddlCategory.DataSource = CategoryRepository.GetActive();
            ddlCategory.DataBind();
        }

        // Keeps the posted file name recognisable but limits it to characters that are safe
        // in a URL and accepted by revImageUrl.
        /// <summary>
        /// A name under Content/Images that nothing else is using. SaveAs
        /// overwrites, so re-using a photo file name silently replaced another
        /// product's picture. Mirrors the helper in AddProduct.
        /// </summary>
        private static string UniqueImageName(string folder, string fileName)
        {
            string baseName = Path.GetFileNameWithoutExtension(fileName);
            string extension = Path.GetExtension(fileName);
            string candidate = fileName;

            for (int n = 1; n <= 1000 && File.Exists(Path.Combine(folder, candidate)); n++)
            {
                candidate = baseName + "-" + n + extension;
            }

            return candidate;
        }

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
