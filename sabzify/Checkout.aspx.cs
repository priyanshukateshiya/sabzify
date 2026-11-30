using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Web.UI;

namespace sabzify
{
    public partial class Checkout : Page
    {
        private int _selectedPaymentMethodId;

        protected void Page_Load(object sender, EventArgs e)
        {
            // Site.Master's hidden search button is the first submit control in the
            // form, so Enter in any field on this page posted back through it - this
            // page's validators never ran and btnPlaceOrder_Click never fired.
            Form.DefaultButton = btnPlaceOrder.UniqueID;

            AuthHelper.RequireAuth(this);

            if (!IsPostBack)
            {
                PrefillFromProfile();
            }

            // Bound on every request, including postbacks, so the radio list and
            // the summary exist when the handler runs.
            BindPaymentMethods();
            BindSummary();
        }

        /// <summary>
        /// Fills the delivery form from the customer's default saved address, or
        /// failing that from their profile. The boxes used to carry placeholder
        /// names like "vivek makvana" and nothing was ever prefilled.
        /// </summary>
        private void PrefillFromProfile()
        {
            User user = AuthHelper.GetCurrentUser(Session);
            if (user == null)
            {
                return;
            }

            Address address = AddressRepository.GetDefault(user.UserId);

            if (address != null)
            {
                txtFullName.Text = address.FullName;
                txtPhone.Text = address.FullPhone;
                // StreetLine, not SingleLine: City, State and Pincode have their
                // own boxes below, so the flat form would otherwise carry them
                // twice and BuildAddressSnapshot would store them twice.
                txtAddress.Text = address.StreetLine;
                txtCity.Text = address.City;
                txtState.Text = address.State;
                txtPincode.Text = address.Pincode;

                // Remembered so the order can be linked to the address it was
                // shipped to, not just carry a flattened copy of it.
                ViewState["AddressId"] = address.AddressId;
                return;
            }

            txtFullName.Text = user.DisplayName;
            txtPhone.Text = user.Mobile;
            txtAddress.Text = user.Address;
            txtCity.Text = user.City;
            txtState.Text = user.State;
            txtPincode.Text = user.Pincode;
        }

        private void BindPaymentMethods()
        {
            List<PaymentMethod> methods = PaymentRepository.GetActiveMethods();

            // The posted value is only honoured if it names a method that is
            // actually active - a crafted id cannot select a disabled method or
            // one that does not exist.
            int posted;
            string raw = Request.Form["PaymentMethodId"];
            _selectedPaymentMethodId =
                (!string.IsNullOrEmpty(raw) &&
                 int.TryParse(raw, out posted) &&
                 methods.Any(m => m.PaymentMethodId == posted))
                    ? posted
                    : methods.Select(m => m.PaymentMethodId).FirstOrDefault();

            rptPaymentMethods.DataSource = methods;
            rptPaymentMethods.DataBind();

            phNoPaymentMethods.Visible = methods.Count == 0;
            btnPlaceOrder.Enabled = methods.Count > 0;
        }

        /// <summary>Marks the chosen radio. Called from the repeater template.</summary>
        protected bool IsSelectedMethod(object paymentMethodId)
        {
            int id;
            return int.TryParse(Convert.ToString(paymentMethodId, CultureInfo.InvariantCulture), out id)
                   && id == _selectedPaymentMethodId;
        }

        private List<CartLine> BindSummary()
        {
            List<CartLine> lines = CartRepository.GetLines(AuthHelper.GetCurrentUserId(Session))
                                                 .Where(l => l.IsAvailable)
                                                 .ToList();

            rptSummary.DataSource = lines;
            rptSummary.DataBind();

            OrderTotals totals = SettingsRepository.CalculateTotals(lines.Sum(l => l.LineTotal));

            litSubtotal.Text = Money(totals.Subtotal);
            litDelivery.Text = Money(totals.DeliveryCharge);
            litDiscount.Text = Money(totals.Discount);
            litTotal.Text = Money(totals.Total);

            return lines;
        }

        protected void btnPlaceOrder_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            User user = AuthHelper.GetCurrentUser(Session);
            if (user == null)
            {
                Response.Redirect("~/Login.aspx", false);
                Context.ApplicationInstance.CompleteRequest();
                return;
            }

            // Read again at the moment of ordering rather than trusting the
            // rendered summary: prices and stock can both have moved.
            List<CartLine> lines = CartRepository.GetLines(user.UserId);

            if (lines.Count == 0)
            {
                ShowError("Your cart is empty.");
                return;
            }

            List<CartLine> unavailable = lines.Where(l => !l.IsAvailable).ToList();
            if (unavailable.Count > 0)
            {
                ShowError("These are no longer available in the quantity you asked for: " +
                          string.Join(", ", unavailable.Select(l => l.ProductName)) +
                          ". Please go back to your cart.");
                return;
            }

            if (_selectedPaymentMethodId <= 0)
            {
                ShowError("Please choose a payment method.");
                return;
            }

            OrderTotals totals = SettingsRepository.CalculateTotals(lines.Sum(l => l.LineTotal));

            int addressId;
            Order order = new Order
            {
                UserId = user.UserId,
                CustomerName = txtFullName.Text.Trim(),
                CustomerEmail = user.Email,
                CustomerPhone = txtPhone.Text.Trim(),
                Status = "Pending",
                PaymentMethodId = _selectedPaymentMethodId,
                DeliveryAddressId = int.TryParse(Convert.ToString(ViewState["AddressId"]), out addressId)
                    ? (int?)addressId
                    : null,
                DeliveryAddress = BuildAddressSnapshot(),
                DeliverySlot = rblSlot.SelectedValue,
                Subtotal = totals.Subtotal,
                DeliveryCharge = totals.DeliveryCharge,
                Discount = totals.Discount,
                TotalAmount = totals.Total,
                Items = lines.Select(l => new OrderItem
                {
                    ProductId = l.ProductId,
                    ProductName = l.ProductName,
                    Unit = l.Unit,
                    Quantity = l.Quantity,
                    Price = l.Price
                }).ToList()
            };

            // One transaction writes the order, its lines, the stock decrements,
            // the first status-history entry and the payment row. If any part
            // fails - including a product selling out between the check above and
            // this call - none of it is written.
            string error;
            Order placed = OrderRepository.PlaceOrder(order, out error);

            if (placed == null)
            {
                ShowError(error ?? "We could not place your order. Please try again.");
                return;
            }

            // The cart is emptied inside PlaceOrder's transaction, so there is
            // nothing to clear here: doing it afterwards meant the order could
            // commit while the basket survived.

            Response.Redirect(
                "~/OrderConfirmation.aspx?orderId=" + Server.UrlEncode(placed.OrderNumber), false);
            Context.ApplicationInstance.CompleteRequest();
        }

        /// <summary>
        /// The flattened delivery address stored on the order. A snapshot, so a
        /// later edit to the saved address cannot change what a past invoice says
        /// was shipped to.
        /// </summary>
        private string BuildAddressSnapshot()
        {
            string[] parts =
            {
                txtAddress.Text.Trim(),
                txtCity.Text.Trim(),
                txtState.Text.Trim()
            };

            string joined = string.Join(", ", parts.Where(p => !string.IsNullOrWhiteSpace(p)));
            string pincode = txtPincode.Text.Trim();

            return pincode.Length > 0 ? joined + " - " + pincode : joined;
        }

        private void ShowError(string message)
        {
            lblCheckoutError.Text = Server.HtmlEncode(message);
            lblCheckoutError.Visible = true;
            BindSummary();
        }

        private static string Money(decimal amount)
        {
            return amount.ToString("0.00", CultureInfo.InvariantCulture);
        }
    }
}
