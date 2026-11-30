<%@ Page Title="Track Your Order" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="TrackOrder.aspx.cs" Inherits="sabzify.TrackOrder" UnobtrusiveValidationMode="None" ResponseEncoding="utf-8" %>

<asp:Content ID="TrackOrderContent" ContentPlaceHolderID="MainContent" runat="server">

    <%-- Page-scoped styles. Every selector starts with .track-page (the page
         background is the one exception: it has to reach .site-main). --%>
    <style>
        .site-main:has(.track-page) {
            background: #F7FAFC;
        }

        .track-page {
            max-width: 1100px;
            margin: 0 auto;
            padding: 32px 24px 56px;
            color: #111827;
        }

        /* Page header ------------------------------------------------------ */
        .track-page .track-head {
            margin-bottom: 24px;
        }

        .track-page h1.track-title {
            margin: 0 0 4px;
            font-size: 30px;
            font-weight: 700;
            color: #111827;
        }

        .track-page .track-order-no {
            margin: 0;
            font-size: 12px;
            color: #6B7280;
        }

        /* Two-column shell ------------------------------------------------- */
        .track-page .track-cols {
            display: flex;
            align-items: flex-start;
            gap: 20px;
        }

        .track-page .track-main {
            flex: 1 1 auto;
            min-width: 0;
        }

        .track-page .track-side {
            display: flex;
            flex: 0 0 330px;
            flex-direction: column;
            gap: 16px;
            min-width: 0;
        }

        .track-page .track-card {
            border: 1px solid #E8EDF2;
            border-radius: 10px;
            background: #FFFFFF;
        }

        /* Status card ------------------------------------------------------ */
        .track-page .track-status {
            min-height: 190px;
            padding: 24px;
        }

        .track-page .track-eta {
            margin: 0 0 32px;
            font-size: 16px;
            font-weight: 600;
            color: #111827;
        }

        /* Progress tracker -------------------------------------------------
           The two connector bars are inset by half a circle on each side so
           the line runs from the first circle's centre to the last one's. */
        .track-page .track-steps {
            position: relative;
            display: flex;
            justify-content: space-between;
        }

        .track-page .track-line,
        .track-page .track-line-done {
            position: absolute;
            top: 14px;
            left: 15px;
            right: 15px;
            height: 2px;
            background: #E3E8E4;
        }

        .track-page .track-line-done {
            right: auto;
            width: calc((100% - 30px) * .75);
            background: #1B7A3A;
        }

        .track-page .track-step {
            position: relative;
            z-index: 1;
            flex: 1 1 0;
            text-align: center;
        }

        .track-page .track-dot {
            display: flex;
            align-items: center;
            justify-content: center;
            width: 30px;
            height: 30px;
            margin: 0 auto;
            border-radius: 50%;
            background: #1B7A3A;
        }

        .track-page .track-dot svg {
            width: 14px;
            height: 14px;
            fill: #FFFFFF;
        }

        .track-page .track-step--pending .track-dot {
            background: #D7DCD8;
        }

        .track-page .track-step--current .track-dot {
            border: 2px solid #1B7A3A;
            background: #FFFFFF;
            box-shadow: 0 0 0 4px rgba(27, 122, 58, .15);
        }

        .track-page .track-step--current .track-dot svg {
            fill: #1B7A3A;
        }

        .track-page .track-step-label {
            margin-top: 10px;
            font-size: 11px;
            font-weight: 600;
            color: #374151;
        }

        .track-page .track-step--current .track-step-label {
            color: #1B7A3A;
        }

        .track-page .track-step--pending .track-step-label {
            color: #9CA3AF;
        }

        .track-page .track-step-time {
            margin-top: 3px;
            font-size: 10px;
            color: #9CA3AF;
        }

        /* Side cards ------------------------------------------------------- */
        .track-page .track-side .track-card {
            padding: 18px;
        }

        .track-page .track-card-title {
            padding-bottom: 12px;
            margin-bottom: 14px;
            border-bottom: 1px solid #EEF1F4;
            font-size: 14px;
            font-weight: 600;
            color: #111827;
        }

        /* Delivery partner -------------------------------------------------- */
        .track-page .track-partner {
            display: flex;
            align-items: center;
            gap: 12px;
        }

        .track-page .track-avatar {
            flex: none;
            width: 36px;
            height: 36px;
            border-radius: 50%;
            background: #E8EDE9;
        }

        .track-page .track-partner-name {
            flex: 1 1 auto;
            min-width: 0;
            font-size: 13px;
            font-weight: 500;
            color: #111827;
        }

        .track-page .track-call {
            display: flex;
            flex: none;
            align-items: center;
            justify-content: center;
            width: 34px;
            height: 34px;
            padding: 0;
            border: none;
            border-radius: 50%;
            background: #1B7A3A;
            cursor: pointer;
        }

        .track-page .track-call:hover {
            background: #166A32;
        }

        .track-page .track-call svg {
            width: 15px;
            height: 15px;
            fill: #FFFFFF;
        }

        /* Order summary ----------------------------------------------------- */
        .track-page .track-item {
            display: flex;
            justify-content: space-between;
            gap: 12px;
            margin-bottom: 9px;
            font-size: 11px;
            color: #4B5563;
        }

        .track-page .track-item-amount {
            flex: none;
            font-weight: 600;
            color: #111827;
        }

        .track-page .track-divider {
            height: 1px;
            margin: 14px 0 12px;
            background: #EEF1F4;
        }

        .track-page .track-foot {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 12px;
        }

        .track-page .track-count {
            font-size: 11px;
            color: #6B7280;
        }

        .track-page .track-total {
            font-size: 17px;
            font-weight: 700;
            color: #1B7A3A;
        }

        /* Responsive -------------------------------------------------------- */
        @media (max-width: 1024px) {
            .track-page .track-side {
                flex-basis: 300px;
            }
        }

        @media (max-width: 768px) {
            .track-page .track-cols {
                display: block;
            }

            .track-page .track-side {
                margin-top: 16px;
            }

            .track-page h1.track-title {
                font-size: 24px;
            }

            .track-page .track-status {
                padding: 20px 14px;
            }

            .track-page .track-step {
                padding: 0 2px;
            }

            .track-page .track-step-label {
                font-size: 10px;
            }
        }

        @media (max-width: 480px) {
            .track-page .track-status {
                padding: 18px 10px;
            }

            .track-page .track-dot {
                width: 26px;
                height: 26px;
            }

            .track-page .track-dot svg {
                width: 12px;
                height: 12px;
            }

            .track-page .track-line,
            .track-page .track-line-done {
                top: 12px;
                left: 13px;
                right: 13px;
            }

            .track-page .track-line-done {
                right: auto;
                width: calc((100% - 26px) * .75);
            }

            .track-page .track-step {
                padding: 0 1px;
            }

            .track-page .track-step-label {
                font-size: 9px;
            }

            .track-page .track-step-time {
                display: none;
            }
        }
    </style>

    <div class="track-page">

        <div class="track-head">
            <h1 class="track-title">Track Your Order</h1>
            <p class="track-order-no">Order #<asp:Literal ID="litOrderNumber" runat="server" /></p>
        </div>

        <div class="track-cols">

            <div class="track-main">
                <div class="track-card track-status">

                    <p class="track-eta"><asp:Literal ID="litEta" runat="server" /></p>

                    <%-- Five hardcoded stages with invented times until now, the
                         fourth always "current" whatever the order was doing.

                         The stage list is driven by dbo.OrderStatusHistory and the
                         order's current status. It is four stages, not five:
                         CK_Orders_Status allows Pending, Confirmed, Out for
                         Delivery, Delivered and Cancelled, so the old "Packing"
                         step could never be reached by anything and has no row to
                         read. A cancelled order renders its own single stage. --%>
                    <div class="track-steps">
                        <span class="track-line"></span>
                        <span class="track-line-done" id="trackLineDone" runat="server"></span>

                        <asp:Repeater ID="rptSteps" runat="server">
                            <ItemTemplate>
                                <div class='<%# "track-step " + Eval("CssModifier") %>'>
                                    <div class="track-dot">
                                        <%# StageIcon(Eval("Status")) %>
                                    </div>
                                    <div class="track-step-label"><%# Server.HtmlEncode(Eval("Label").ToString()) %></div>
                                    <div class="track-step-time"><%# Server.HtmlEncode(Eval("TimeText").ToString()) %></div>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>

                    </div>

                </div>
            </div>

            <div class="track-side">

                <%-- This card was headed "Delivery Partner" and showed the literal
                     name "Pratik Nakum" to every visitor. There is no courier table
                     in the schema and no screen that assigns one, so there is
                     nothing real to put under that heading. It shows the order's
                     own delivery details instead - which is data that exists. --%>
                <div class="track-card">
                    <div class="track-card-title">Delivering To</div>
                    <div class="track-partner">
                        <div class="track-avatar<%= AvatarClass %>" style="<%= AvatarStyle %>"><span class="pf-initials"><%: AvatarInitials %></span></div>
                        <div class="track-partner-name"><asp:Literal ID="litCustomerName" runat="server" /></div>
                    </div>
                    <p class="track-item"><asp:Literal ID="litDeliveryAddress" runat="server" /></p>
                    <p class="track-item"><asp:Literal ID="litCustomerPhone" runat="server" /></p>
                </div>

                <div class="track-card">
                    <div class="track-card-title">Order Summary</div>

                    <asp:Repeater ID="rptItems" runat="server">
                        <ItemTemplate>
                            <div class="track-item">
                                <span><%# Server.HtmlEncode(Eval("ProductName").ToString()) %> (<%# Eval("Quantity") %> <%# Server.HtmlEncode(Eval("Unit").ToString()) %>)</span>
                                <span class="track-item-amount">&#8377;<%# Eval("Total", "{0:0.##}") %></span>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>

                    <div class="track-divider"></div>

                    <div class="track-foot">
                        <span class="track-count">Total Items: <asp:Literal ID="litItemCount" runat="server" /></span>
                        <span class="track-total">&#8377;<asp:Literal ID="litTotal" runat="server" /></span>
                    </div>
                </div>

            </div>

        </div>

    </div>

</asp:Content>
