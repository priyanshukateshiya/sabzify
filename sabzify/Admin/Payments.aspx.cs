using System;
using System.Collections.Generic;
using System.Globalization;
using System.Web.UI;
using System.Web.UI.WebControls;

namespace sabzify.Admin
{
    public partial class Payments : System.Web.UI.Page
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            AuthHelper.RequireAdminAuth(this);

            if (!IsPostBack)
            {
                BindTotals();
                BindLedger();
            }
        }

        protected void btnSearch_Click(object sender, EventArgs e)
        {
            if (!Page.IsValid)
            {
                return;
            }

            BindTotals();
            BindLedger();
        }

        /// <summary>
        /// The three statuses CK_Payments_Status permits. Anything else cannot
        /// be stored today, but the ledger must still render it legibly rather
        /// than crash or show an empty cell if it ever appears.
        /// </summary>
        private static readonly string[] KnownStatuses = { "Pending", "Completed", "Refunded" };

        /// <summary>
        /// CSS class for a ledger status pill.
        ///
        /// The markup used to build this as "pay-pill is-" + Eval("Status")
        /// .ToString().ToLowerInvariant(), which throws NullReferenceException
        /// on a null and emits a class no stylesheet defines for anything
        /// unexpected. dbo.Payments.Status is NOT NULL and CHECK-constrained, so
        /// neither can happen from this schema - this is a guard, not a fix for
        /// an observed fault.
        /// </summary>
        protected string StatusPillClass(object status)
        {
            string value = Normalise(status);
            return value == null ? "pay-pill is-unknown" : "pay-pill is-" + value.ToLowerInvariant();
        }

        /// <summary>
        /// Text for a ledger status pill, HTML-encoded. An unrecognised or
        /// missing value renders as "Unknown" - deliberately NOT as Pending or
        /// Completed, because inventing a payment state is worse than showing
        /// that the stored one cannot be interpreted.
        /// </summary>
        protected string StatusPillText(object status)
        {
            string value = Normalise(status);
            return Server.HtmlEncode(value ?? "Unknown");
        }

        /// <summary>Returns the status when it is one we recognise, else null.</summary>
        private static string Normalise(object status)
        {
            string value = status == null || status == DBNull.Value
                ? null
                : status.ToString().Trim();

            if (string.IsNullOrEmpty(value))
            {
                return null;
            }

            foreach (string known in KnownStatuses)
            {
                if (string.Equals(value, known, StringComparison.OrdinalIgnoreCase))
                {
                    return known;
                }
            }

            return null;
        }

        /// <summary>
        /// Manual Cash-on-Delivery settlement.
        ///
        /// The posted id is parsed and range-checked here and the eligibility
        /// rules are enforced again inside PaymentRepository.Settle, under a
        /// lock - the hidden button and this handler are both conveniences, not
        /// the control. A forged post naming a payment whose order is not
        /// delivered, or one already settled, is refused by the repository.
        ///
        /// CSRF needs nothing here: every postback already carries a ViewState
        /// MAC keyed to this browser (Global.asax), so a cross-site post is
        /// rejected by the framework before this method runs.
        /// </summary>
        protected void rptPayments_ItemCommand(object source, RepeaterCommandEventArgs e)
        {
            if (!string.Equals(e.CommandName, "SettlePayment", StringComparison.Ordinal))
            {
                return;
            }

            // Re-assert authorisation on the postback, not just on the GET.
            AuthHelper.RequireAdminAuth(this);

            int paymentId;
            if (e.CommandArgument == null ||
                !int.TryParse(e.CommandArgument.ToString(), NumberStyles.Integer,
                              CultureInfo.InvariantCulture, out paymentId) ||
                paymentId <= 0)
            {
                ShowNote("That payment could not be identified.", false);
                BindTotals();
                BindLedger();
                return;
            }

            // The audit trail records who settled it. RequireAdminAuth above has
            // already established that there is a signed-in administrator;
            // GetCurrentAdminId returns 0 if that ever stops being true, and the
            // repository stores 0 as NULL rather than inventing an identity.
            int adminUserId = AuthHelper.GetCurrentAdminId(Session);

            PaymentSettlement outcome = PaymentRepository.Settle(
                paymentId, adminUserId > 0 ? (int?)adminUserId : null);

            switch (outcome)
            {
                case PaymentSettlement.Settled:
                    // Deliberately worded as a manual record, not a verified
                    // or gateway-confirmed payment.
                    ShowNote("Recorded as collected. The payment is now marked Completed.", true);
                    break;
                case PaymentSettlement.AlreadySettled:
                    ShowNote("That payment was already settled - nothing was changed.", false);
                    break;
                case PaymentSettlement.OrderNotDelivered:
                    ShowNote("That order has not been delivered yet, so the cash cannot have been collected.", false);
                    break;
                case PaymentSettlement.NotPending:
                    ShowNote("Only a pending payment can be settled.", false);
                    break;
                case PaymentSettlement.NotFound:
                    ShowNote("That payment no longer exists.", false);
                    break;
                case PaymentSettlement.SystemError:
                    // Deliberately silent about SQL, object names and the
                    // exception itself: what an administrator needs is that the
                    // payment is untouched and where the detail was written -
                    // not what threw. The full exception went to the server
                    // error log through Db.Report.
                    ShowNote("Settlement is unavailable at the moment because of a problem on the server. " +
                             "Nothing was changed and this payment is still pending. " +
                             "The details have been written to the server error log.", false);
                    break;
                default:
                    ShowNote("The payment could not be settled. Nothing was changed.", false);
                    break;
            }

            // Re-read both: the KPI cards move the moment a payment settles.
            BindTotals();
            BindLedger();
        }

        private void ShowNote(string message, bool success)
        {
            litSettleNote.Text = Server.HtmlEncode(message);
            paySettleNote.Attributes["class"] = success ? "pay-note" : "pay-note is-error";
            phSettleNote.Visible = true;
        }

        /// <summary>
        /// The three KPI cards. Every figure here was a literal: Rs 1,24,500,
        /// 842, 14, "+12% from last month" and "98% success rate".
        /// </summary>
        private void BindTotals()
        {
            PaymentTotals totals = PaymentRepository.GetTotals();

            // N2: this is money. With "N0" a settled total of 476.50 displayed as
            // 477, which disagreed with the ledger rows underneath it. The two
            // counts below stay N0 because they are counts, not amounts.
            litRevenue.Text = totals.Completed.ToString("N2", IndianFormat);
            litCompletedCount.Text = totals.CompletedCount.ToString("N0", CultureInfo.InvariantCulture);
            litPendingCount.Text = totals.PendingCount.ToString("N0", CultureInfo.InvariantCulture);

            litSuccessRate.Text = totals.Count == 0
                ? "No transactions yet"
                : totals.SuccessRatePercent + "% success rate";

            int? trend = totals.MonthOverMonthPercent;
            litRevenueTrend.Text = trend.HasValue
                ? string.Format(CultureInfo.InvariantCulture, "{0}{1}% from last month",
                                trend.Value >= 0 ? "+" : string.Empty, trend.Value)
                : "No revenue last month to compare";
        }

        private void BindLedger()
        {
            List<Payment> payments = PaymentRepository.Search(txtSearch.Text.Trim(), null);

            rptPayments.DataSource = payments;
            rptPayments.DataBind();

            phNoPayments.Visible = payments.Count == 0;
        }

        /// <summary>
        /// Indian digit grouping (1,24,500 rather than 124,500), which is the
        /// format the revenue card was written in.
        /// </summary>
        private static readonly CultureInfo IndianFormat = CultureInfo.GetCultureInfo("en-IN");
    }
}
