<%@ Page Title="My Orders" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="MyOrders.aspx.cs" Inherits="sabzify.MyOrders" UnobtrusiveValidationMode="None" ResponseEncoding="utf-8" %>
<%@ Register Src="~/AccountSidebar.ascx" TagPrefix="uc" TagName="AccountSidebar" %>

<asp:Content ID="MyOrdersContent" ContentPlaceHolderID="MainContent" runat="server">

    <style>
        .site-main:has(.acct-page) {
            background: #F3F7EC;
        }

        /* Page header ------------------------------------------------------ */
        .acct-page .orders-head {
            margin-bottom: 22px;
        }

        .acct-page h1.orders-title {
            margin: 0 0 6px;
            font-size: 24px;
            font-weight: 700;
            color: #111827;
        }

        .acct-page .orders-sub {
            margin: 0;
            font-size: 13px;
            color: #6B7280;
        }

        /* Two-column orders display inside right panel ---------------------- */
        .acct-page .orders-cols {
            display: flex;
            align-items: flex-start;
            gap: 18px;
        }

        .acct-page .orders-main {
            flex: 1 1 auto;
            min-width: 0;
        }

        .acct-page .orders-side {
            display: flex;
            flex: 0 0 290px;
            flex-direction: column;
            gap: 16px;
            min-width: 0;
        }

        .acct-page .orders-card {
            border: 1px solid #EEF1EC;
            border-radius: 10px;
            background: #FFFFFF;
        }

        /* Status pills ----------------------------------------------------- */
        .acct-page .orders-pill {
            display: inline-flex;
            align-items: center;
            gap: 5px;
            padding: 4px 10px;
            border-radius: 999px;
            font-size: 10px;
            font-weight: 600;
        }

        .acct-page .orders-pill svg {
            flex: none;
            width: 11px;
            height: 11px;
            fill: currentColor;
        }

        .acct-page .orders-pill--pending {
            background: #FFF3E0;
            color: #E8871E;
        }

        .acct-page .orders-pill--shipping {
            background: #E8F1FB;
            color: #2D6CB5;
        }

        .acct-page .orders-pill--done {
            background: #E6F4EA;
            color: #1B7A3A;
        }

        .acct-page .orders-pill--cancelled {
            background: #F3F4F6;
            color: #6B7280;
        }

        /* Server-side message, e.g. an order that can no longer be cancelled. */
        .acct-page .orders-error {
            display: block;
            margin-bottom: 14px;
            padding: 10px 12px;
            border-radius: 8px;
            background: #FFEBEE;
            border: 1px solid #FFCDD2;
            color: #C62828;
            font-size: 13px;
        }

        /* Featured order card ---------------------------------------------- */
        .acct-page .orders-featured {
            overflow: hidden;
            box-shadow: 0 1px 3px rgba(17, 24, 39, .06);
            transition: opacity .25s ease;
        }

        .acct-page .orders-featured.is-cancelled {
            opacity: .6;
        }

        .acct-page .orders-featured-top {
            display: flex;
            align-items: flex-start;
            justify-content: space-between;
            gap: 16px;
            padding: 18px 20px;
        }

        .acct-page .orders-featured-no {
            margin: 10px 0 4px;
            font-size: 19px;
            font-weight: 600;
            color: #111827;
        }

        .acct-page .orders-featured-date {
            margin: 0;
            font-size: 11px;
            color: #6B7280;
        }

        .acct-page .orders-featured-money {
            flex: none;
            text-align: right;
        }

        .acct-page .orders-featured-total {
            font-size: 19px;
            font-weight: 700;
            color: #111827;
        }

        .acct-page .orders-featured-count {
            margin-top: 4px;
            font-size: 11px;
            color: #6B7280;
        }

        /* Item chips -------------------------------------------------------- */
        .acct-page .orders-items {
            display: flex;
            gap: 12px;
            padding: 0 20px 18px;
        }

        .acct-page .orders-chip {
            display: flex;
            align-items: center;
            gap: 10px;
            min-width: 140px;
            padding: 8px 12px;
            border: 1px solid #EEF1EC;
            border-radius: 8px;
        }

        .acct-page .orders-chip-thumb {
            flex: none;
            width: 30px;
            height: 30px;
            overflow: hidden;
            border-radius: 6px;
            background: #F4F6F2;
        }

        .acct-page .orders-chip-thumb img {
            display: block;
            width: 100%;
            height: 100%;
            object-fit: cover;
        }

        .acct-page .orders-chip-name {
            font-size: 11px;
            font-weight: 600;
            color: #111827;
        }

        .acct-page .orders-chip-unit {
            margin-top: 2px;
            font-size: 10px;
            color: #6B7280;
        }

        .acct-page .orders-divider {
            height: 1px;
            background: #F1F3EF;
        }

        /* Featured footer --------------------------------------------------- */
        .acct-page .orders-featured-foot {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
            padding: 14px 20px;
        }

        .acct-page .orders-btn {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            height: 32px;
            padding: 0 16px;
            border: 1px solid #C9D3C4;
            border-radius: 6px;
            background: #FFFFFF;
            color: #374151;
            font-family: inherit;
            font-size: 12px;
            cursor: pointer;
        }

        .acct-page .orders-btn:hover {
            background: #F6F8F4;
        }

        .acct-page .orders-btn--cancel {
            border-color: #E8B4B4;
            color: #C0392B;
        }

        .acct-page .orders-btn--cancel:hover {
            background: #FDF3F3;
        }

        /* Inline confirm row ------------------------------------------------ */
        .acct-page .orders-confirm {
            display: none;
            align-items: center;
            gap: 10px;
        }

        .acct-page .orders-confirm.is-shown {
            display: flex;
        }

        .acct-page .orders-confirm-text {
            font-size: 12px;
            color: #374151;
        }

        .acct-page .orders-confirm-yes {
            height: 28px;
            padding: 0 12px;
            border: none;
            border-radius: 6px;
            background: #C0392B;
            color: #FFFFFF;
            font-family: inherit;
            font-size: 11px;
            font-weight: 600;
            cursor: pointer;
        }

        .acct-page .orders-confirm-yes:hover {
            background: #A93226;
        }

        .acct-page .orders-confirm-no {
            height: 28px;
            padding: 0 12px;
            border: 1px solid #C9D3C4;
            border-radius: 6px;
            background: #FFFFFF;
            color: #374151;
            font-family: inherit;
            font-size: 11px;
            cursor: pointer;
        }

        .acct-page .orders-confirm-no:hover {
            background: #F6F8F4;
        }

        /* Side cards -------------------------------------------------------- */
        .acct-page .orders-side .orders-card {
            padding: 16px;
        }

        .acct-page .orders-side-no {
            margin: 10px 0 4px;
            font-size: 15px;
            font-weight: 600;
            color: #111827;
        }

        .acct-page .orders-side-date {
            margin: 0;
            font-size: 10px;
            color: #6B7280;
        }

        .acct-page .orders-side-row {
            display: flex;
            align-items: baseline;
            justify-content: space-between;
            gap: 12px;
            margin-top: 12px;
        }

        .acct-page .orders-side-total {
            font-size: 17px;
            font-weight: 700;
            color: #111827;
        }

        .acct-page .orders-side-note {
            font-size: 10px;
            color: #6B7280;
            text-align: right;
        }

        .acct-page .orders-side-btn {
            display: block;
            width: 100%;
            height: 34px;
            margin-top: 14px;
            padding: 0;
            border: 1px solid #1B3A6B;
            border-radius: 6px;
            background: #FFFFFF;
            color: #1B3A6B;
            font-family: inherit;
            font-size: 12px;
            font-weight: 600;
            cursor: pointer;
        }

        .acct-page .orders-side-btn:hover {
            background: #F4F7FB;
        }

        /* Delivered card ---------------------------------------------------- */
        .acct-page .orders-done-top {
            display: flex;
            align-items: flex-start;
            justify-content: space-between;
            gap: 12px;
        }

        .acct-page .orders-done-total {
            flex: none;
            font-size: 15px;
            font-weight: 700;
            color: #111827;
        }

        .acct-page .orders-done-no {
            margin: 12px 0 4px;
            font-size: 15px;
            font-weight: 600;
            color: #111827;
        }

        .acct-page .orders-link {
            display: inline-flex;
            align-items: center;
            gap: 4px;
            margin-top: 14px;
            padding: 0;
            border: none;
            background: none;
            color: #1B7A3A;
            font-family: inherit;
            font-size: 11px;
            font-weight: 600;
            cursor: pointer;
        }

        .acct-page .orders-link:hover {
            text-decoration: underline;
        }

        @media (max-width: 900px) {
            .acct-page .orders-cols {
                display: block;
            }

            .acct-page .orders-side {
                margin-top: 16px;
                flex-basis: auto;
            }
        }

        @media (max-width: 480px) {
            .acct-page .orders-featured-top {
                display: block;
            }

            .acct-page .orders-featured-money {
                margin-top: 12px;
                text-align: left;
            }

            .acct-page .orders-items {
                display: block;
            }

            .acct-page .orders-chip {
                min-width: 0;
            }

            .acct-page .orders-chip + .orders-chip {
                margin-top: 12px;
            }

            .acct-page .orders-featured-foot {
                display: block;
            }

            .acct-page .orders-featured-foot .orders-btn {
                width: 100%;
            }

            .acct-page .orders-featured-foot .orders-btn + .orders-btn {
                margin-top: 8px;
            }

            .acct-page .orders-confirm {
                flex-wrap: wrap;
            }
        }
    </style>

    <div class="acct-page">

        <div class="pf-cols">

            <uc:AccountSidebar runat="server" ID="acctSidebar" ActivePage="Orders" />

            <div class="pf-main">

                <div class="orders-head">
                    <h1 class="orders-title">My Orders</h1>
                    <p class="orders-sub">Review your recent purchases and their delivery status.</p>
                </div>

                <%-- Was three hardcoded order cards - ORD003, ORD002 and ORD001,
                     one customer's orders shown to every signed-in visitor. The
                     layout is unchanged: the newest order is the large card on the
                     left, the rest are the smaller cards on the right. Both now
                     come from dbo.Orders, filtered to the signed-in customer. --%>
                <asp:Label ID="lblOrdersError" runat="server" Visible="false" EnableViewState="false"
                    CssClass="orders-error" role="alert" />

                <asp:PlaceHolder ID="phHasOrders" runat="server">
                <div class="orders-cols">

                    <div class="orders-main">
                        <asp:PlaceHolder ID="phFeatured" runat="server">
                        <div class="orders-card orders-featured" id="ordFeatured">

                            <div class="orders-featured-top">
                                <div>
                                    <%-- The modifier class is set in code-behind: this span is
                                         outside any data-bound container, so a <%# %> expression
                                         here would never be evaluated. --%>
                                    <span class="orders-pill" id="ordPill" runat="server" clientidmode="Static">
                                        <svg viewBox="0 0 24 24" aria-hidden="true">
                                            <path d="M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm1 5v5.3l3.7 2.2-1 1.6-4.7-2.8V7z" />
                                        </svg>
                                        <span id="ordPillText"><asp:Literal ID="litFeaturedStatus" runat="server" /></span>
                                    </span>
                                    <h2 class="orders-featured-no">Order #<asp:Literal ID="litFeaturedNumber" runat="server" /></h2>
                                    <p class="orders-featured-date">Placed on <asp:Literal ID="litFeaturedDate" runat="server" /></p>
                                    <p class="orders-featured-date" style="margin-top:2px; color:#166534;">Payment: <strong><asp:Literal ID="litFeaturedPayment" runat="server" /></strong></p>
                                </div>
                                <div class="orders-featured-money">
                                    <div class="orders-featured-total">&#8377;<asp:Literal ID="litFeaturedTotal" runat="server" /></div>
                                    <div class="orders-featured-count"><asp:Literal ID="litFeaturedCount" runat="server" /></div>
                                </div>
                            </div>

                            <div class="orders-items">
                                <asp:Repeater ID="rptFeaturedItems" runat="server">
                                    <ItemTemplate>
                                        <div class="orders-chip">
                                            <div class="orders-chip-thumb">
                                                <img src="<%# ItemImageUrl(Eval("ProductId")) %>" alt="<%# Server.HtmlEncode(Eval("ProductName").ToString()) %>" />
                                            </div>
                                            <div>
                                                <div class="orders-chip-name"><%# Server.HtmlEncode(Eval("ProductName").ToString()) %></div>
                                                <div class="orders-chip-unit"><%# Eval("Quantity") %> <%# Server.HtmlEncode(Eval("Unit").ToString()) %></div>
                                            </div>
                                        </div>
                                    </ItemTemplate>
                                </asp:Repeater>
                            </div>

                            <div class="orders-divider"></div>

                            <div class="orders-featured-foot">
                                <asp:HyperLink ID="lnkFeaturedBill" runat="server" CssClass="orders-btn orders-view"
                                    style="display:inline-flex; align-items:center; text-decoration:none;" Text="View Bill" />
                                <asp:HyperLink ID="lnkFeaturedTrack" runat="server" CssClass="orders-btn"
                                    style="display:inline-flex; align-items:center; text-decoration:none;" Text="Track Order" />
                                <%-- A real cancellation now. The button used to open a
                                     confirmation that, whichever way it was answered,
                                     changed nothing. --%>
                                <asp:LinkButton ID="btnCancelOrder" runat="server"
                                    CssClass="orders-btn orders-btn--cancel"
                                    CausesValidation="false"
                                    OnClick="btnCancelOrder_Click"
                                    OnClientClick="return confirm('Cancel this order?');"
                                    Text="Cancel Order" />
                            </div>

                        </div>
                        </asp:PlaceHolder>
                    </div>

                    <div class="orders-side">
                        <asp:Repeater ID="rptOtherOrders" runat="server">
                            <ItemTemplate>
                                <div class="orders-card">
                                    <div class="orders-done-top">
                                        <span class='<%# "orders-pill " + StatusPillClass(Eval("Status")) %>'>
                                            <svg viewBox="0 0 24 24" aria-hidden="true">
                                                <path d="M12 2a10 10 0 1 0 0 20 10 10 0 0 0 0-20zm-1 14.4-4-4L8.4 11l2.6 2.6L15.6 9 17 10.4z" />
                                            </svg>
                                            <%# Server.HtmlEncode(Eval("Status").ToString()) %>
                                        </span>
                                        <span class="orders-done-total">&#8377;<%# Eval("TotalAmount", "{0:N2}") %></span>
                                    </div>
                                    <div class="orders-done-no">Order #<%# Server.HtmlEncode(Eval("OrderNumber").ToString()) %></div>
                                    <p class="orders-side-date">Placed on <%# Eval("OrderDateText") %></p>
                                    <p class="orders-side-date" style="margin-top:2px; color:#166534;">Payment: <strong><%# Server.HtmlEncode(Eval("PaymentMethod").ToString()) %></strong></p>
                                    <a href='<%# "Bill.aspx?orderId=" + Server.UrlEncode(Eval("OrderNumber").ToString()) %>' class="orders-link orders-view" style="display:inline-flex; align-items:center; text-decoration:none;">View Bill &#8594;</a>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>
                    </div>

                </div>
                </asp:PlaceHolder>

                <asp:PlaceHolder ID="phNoOrders" runat="server" Visible="false">
                    <div class="orders-card" style="text-align:center; padding:40px 20px;">
                        <p class="orders-sub" style="margin:0 0 16px;">You have not placed any orders yet.</p>
                        <a href="Vegetables.aspx" class="orders-btn orders-view" style="display:inline-flex; align-items:center; text-decoration:none;">Start Shopping</a>
                    </div>
                </asp:PlaceHolder>

            </div>

        </div>

    </div>

    <%-- The script that used to live here faked a cancellation: "Yes, cancel"
         recoloured the pill to "Cancelled" and changed nothing else, so a reload
         showed the order Pending again. Cancelling is a postback now - it writes
         Orders.Status and an OrderStatusHistory row - and the confirmation is a
         plain confirm() on the button, so there is no DOM state left to manage
         here. --%>

</asp:Content>
