<%@ Page Title="Saved Addresses" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="SavedAddresses.aspx.cs" Inherits="sabzify.SavedAddresses" UnobtrusiveValidationMode="None" ResponseEncoding="utf-8" %>
<%@ Register Src="~/AccountSidebar.ascx" TagPrefix="uc" TagName="AccountSidebar" %>

<asp:Content ID="SavedAddressesContent" ContentPlaceHolderID="MainContent" runat="server">

    <%-- Page-scoped styles. Every selector starts with .acct-page (the page
         background is the one exception: it has to reach .site-main). --%>
    <style>
        .site-main:has(.acct-page) {
            background: #F3F7EC;
        }

        .acct-page {
            max-width: 1040px;
            margin: 0 auto;
            padding: 32px 24px 56px;
            color: #111827;
        }

        /* Sidebar (shared with Profile / PaymentMethods) ------------------- */
        .acct-page .pf-cols {
            display: flex;
            align-items: flex-start;
            gap: 20px;
        }

        .acct-page .pf-side {
            display: flex;
            flex: 0 0 240px;
            flex-direction: column;
            gap: 14px;
            min-width: 0;
        }

        .acct-page .pf-main {
            flex: 1 1 auto;
            min-width: 0;
        }

        .acct-page .pf-card {
            border: 1px solid #EDEFEA;
            border-radius: 10px;
            background: #FFFFFF;
            box-shadow: 0 1px 3px rgba(17, 24, 39, .06);
        }

        .acct-page .pf-user {
            display: flex;
            align-items: center;
            gap: 12px;
            padding: 18px;
        }

        .acct-page .pf-avatar {
            flex: none;
            width: 44px;
            height: 44px;
            border: 1px solid #D8DED4;
            border-radius: 50%;
            background: #FFFFFF;
        }

        .acct-page .pf-user-name {
            font-size: 15px;
            font-weight: 600;
            line-height: 1.25;
            color: #111827;
        }

        .acct-page .pf-user-place {
            display: flex;
            align-items: center;
            gap: 4px;
            margin-top: 4px;
            font-size: 11px;
            color: #6B7280;
        }

        .acct-page .pf-user-place svg {
            flex: none;
            width: 11px;
            height: 11px;
            fill: #1B6E2A;
        }

        .acct-page .pf-nav {
            padding: 8px;
        }

        .acct-page .pf-nav-heading {
            padding: 14px 14px 10px;
            margin-bottom: 8px;
            border-bottom: 1px solid #EFF1ED;
            font-size: 13px;
            font-weight: 600;
            color: #111827;
        }

        .acct-page .pf-nav-item {
            display: flex;
            align-items: center;
            gap: 10px;
            box-sizing: border-box;
            width: 100%;
            padding: 10px 12px;
            border: none;
            border-radius: 8px;
            background: none;
            color: #374151;
            font-family: inherit;
            font-size: 12.5px;
            text-align: left;
            text-decoration: none;
            cursor: pointer;
        }

        .acct-page .pf-nav-item svg {
            flex: none;
            width: 15px;
            height: 15px;
            fill: #6B7280;
        }

        .acct-page .pf-nav-item:hover {
            background: #F5F7F3;
            color: #374151;
        }

        .acct-page .pf-nav-item.is-active {
            background: #E9F3E4;
            color: #1B6E2A;
            font-weight: 600;
        }

        .acct-page .pf-nav-item.is-active svg {
            fill: #1B6E2A;
        }

        .acct-page .pf-nav-divider {
            height: 1px;
            margin: 8px 0;
            background: #EFF1ED;
        }

        .acct-page .pf-nav-item--logout {
            color: #C0392B;
            font-weight: 600;
        }

        .acct-page .pf-nav-item--logout svg {
            fill: #C0392B;
        }

        .acct-page .pf-nav-item--logout:hover {
            background: #FDF3F3;
            color: #C0392B;
        }

        /* Content card ------------------------------------------------------ */
        .acct-page .sa-content {
            padding: 24px;
        }

        .acct-page .sa-head {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 16px;
            margin-bottom: 20px;
        }

        .acct-page h1.sa-title {
            margin: 0;
            font-size: 22px;
            font-weight: 700;
            color: #111827;
        }

        .acct-page .sa-add {
            display: inline-flex;
            flex: none;
            align-items: center;
            gap: 6px;
            height: 30px;
            padding: 0 14px;
            border: none;
            border-radius: 999px;
            background: #1B7A3A;
            color: #FFFFFF;
            font-family: inherit;
            font-size: 11.5px;
            font-weight: 600;
            text-decoration: none;
            cursor: pointer;
        }

        .acct-page .sa-add:hover {
            background: #166A32;
            color: #FFFFFF;
        }

        .acct-page .sa-add svg {
            width: 11px;
            height: 11px;
            fill: currentColor;
        }

        /* Address grid ------------------------------------------------------ */
        .acct-page .sa-grid {
            display: grid;
            grid-template-columns: 1fr 1fr;
            gap: 16px;
        }

        .acct-page .sa-card {
            position: relative;
            padding: 16px;
            border: 1px solid #E6EBE2;
            border-radius: 10px;
            transition: opacity .25s ease;
        }

        .acct-page .sa-card.is-leaving {
            opacity: 0;
        }

        .acct-page .sa-card-top {
            display: flex;
            align-items: center;
            justify-content: space-between;
            gap: 10px;
        }

        .acct-page .sa-type {
            display: flex;
            align-items: center;
            gap: 6px;
            font-size: 13px;
            font-weight: 600;
            color: #111827;
        }

        .acct-page .sa-type svg {
            flex: none;
            width: 13px;
            height: 13px;
            fill: #1B6E2A;
        }

        .acct-page .sa-pill {
            flex: none;
            padding: 3px 9px;
            border-radius: 999px;
            background: #DFF3E2;
            color: #1B6E2A;
            font-size: 9.5px;
            font-weight: 600;
        }

        .acct-page .sa-name {
            margin-top: 10px;
            font-size: 11.5px;
            font-weight: 600;
            color: #374151;
        }

        .acct-page .sa-lines {
            margin-top: 4px;
            font-size: 11px;
            line-height: 1.6;
            color: #6B7280;
        }

        .acct-page .sa-foot {
            display: flex;
            gap: 18px;
            margin-top: 14px;
            padding-top: 12px;
            border-top: 1px solid #F1F3EF;
        }

        .acct-page .sa-link {
            padding: 0;
            border: none;
            background: none;
            font-family: inherit;
            font-size: 11px;
            font-weight: 600;
            cursor: pointer;
        }

        .acct-page .sa-link:hover {
            text-decoration: underline;
        }

        .acct-page .sa-edit {
            color: #1B6E2A;
        }

        .acct-page .sa-delete {
            color: #C0392B;
        }

        .acct-page .sa-default {
            color: #6B7280;
        }

        /* Inline delete confirmation ---------------------------------------- */
        .acct-page .sa-confirm {
            display: none;
            align-items: center;
            gap: 10px;
            margin-top: 14px;
            padding-top: 12px;
            border-top: 1px solid #F1F3EF;
        }

        .acct-page .sa-confirm.is-shown {
            display: flex;
        }

        .acct-page .sa-card.is-confirming .sa-foot {
            display: none;
        }

        .acct-page .sa-confirm-text {
            font-size: 11px;
            color: #374151;
        }

        .acct-page .sa-yes {
            height: 24px;
            padding: 0 10px;
            border: none;
            border-radius: 6px;
            background: #C0392B;
            color: #FFFFFF;
            font-family: inherit;
            font-size: 10.5px;
            font-weight: 600;
            cursor: pointer;
        }

        .acct-page .sa-yes:hover {
            background: #A93226;
        }

        .acct-page .sa-no {
            height: 24px;
            padding: 0 10px;
            border: 1px solid #C9D3C4;
            border-radius: 6px;
            background: #FFFFFF;
            color: #374151;
            font-family: inherit;
            font-size: 10.5px;
            cursor: pointer;
        }

        .acct-page .sa-no:hover {
            background: #F6F8F4;
        }

        /* Empty state -------------------------------------------------------- */
        /* Server-side result of a delete or a default change. */
        .acct-page .sa-message {
            display: block;
            margin: 0 0 14px;
            padding: 10px 12px;
            border-radius: 8px;
            font-size: 13px;
        }

        .acct-page .sa-message--ok {
            background: #E8F5E9;
            border: 1px solid #C8E6C9;
            color: #2E7D32;
        }

        .acct-page .sa-message--err {
            background: #FFEBEE;
            border: 1px solid #FFCDD2;
            color: #C62828;
        }

        .acct-page .sa-empty {
            display: none;
            padding: 48px 24px;
            text-align: center;
        }

        .acct-page .sa-empty.is-shown {
            display: block;
        }

        .acct-page .sa-empty svg {
            width: 34px;
            height: 34px;
            fill: none;
            stroke: #9CA3AF;
            stroke-width: 1.6;
        }

        .acct-page .sa-empty-title {
            margin: 10px 0 14px;
            font-size: 14px;
            font-weight: 600;
            color: #111827;
        }

        /* Responsive ---------------------------------------------------------- */
        @media (max-width: 900px) {
            .acct-page .pf-cols {
                display: block;
            }

            .acct-page .pf-side {
                margin-bottom: 14px;
            }

            .acct-page .pf-nav-list {
                display: flex;
                gap: 8px;
                overflow-x: auto;
            }

            .acct-page .pf-nav-list .pf-nav-item {
                flex: none;
                width: auto;
                white-space: nowrap;
            }
        }

        @media (max-width: 700px) {
            .acct-page .sa-grid {
                grid-template-columns: 1fr;
            }
        }

        @media (max-width: 480px) {
            .acct-page {
                padding: 20px 16px;
            }

            .acct-page h1.sa-title {
                font-size: 18px;
            }

            .acct-page .sa-head {
                display: block;
            }

            .acct-page .sa-add {
                justify-content: center;
                width: 100%;
                margin-top: 12px;
            }
        }
    </style>

    <div class="acct-page">

        <div class="pf-cols">

            <uc:AccountSidebar runat="server" ID="acctSidebar" ActivePage="Addresses" />

            <div class="pf-main">
                <div class="pf-card sa-content">

                    <div class="sa-head">
                        <h1 class="sa-title">Saved Addresses</h1>
                        <a class="sa-add" href="AddAddress.aspx">
                            <svg viewBox="0 0 24 24" aria-hidden="true">
                                <path d="M11 5h2v6h6v2h-6v6h-2v-6H5v-2h6z" />
                            </svg>
                            Add Address
                        </a>
                    </div>

                    <div class="sa-grid" id="saGrid" runat="server" clientidmode="Static">

                        <%-- Two hardcoded cards - a "Home" at Sanskar Park and an
                             "Office" at Kalawad Road - rendered for every customer,
                             because AddAddress.aspx validated eleven fields and then
                             discarded all of them. They come from dbo.Addresses now. --%>
                        <asp:Repeater ID="rptAddresses" runat="server" OnItemCommand="rptAddresses_ItemCommand">
                            <ItemTemplate>
                                <div class="sa-card">
                                    <div class="sa-card-top">
                                        <span class="sa-type">
                                            <%# AddressTypeIcon(Eval("AddressType")) %>
                                            <%# Server.HtmlEncode(Eval("AddressType").ToString()) %>
                                        </span>
                                        <%# (bool)Eval("IsDefault") ? "<span class=\"sa-pill\">Default</span>" : "" %>
                                    </div>
                                    <div class="sa-name"><%# Server.HtmlEncode(Eval("FullName").ToString()) %></div>
                                    <div class="sa-lines"><%# Server.HtmlEncode(Eval("SingleLine").ToString()) %></div>
                                    <div class="sa-foot">
                                        <%-- Edit and Delete were type="button" with a script that
                                             only hid the card. They post back now. --%>
                                        <asp:HyperLink runat="server" CssClass="sa-link sa-edit"
                                            NavigateUrl='<%# "AddAddress.aspx?id=" + Eval("AddressId") %>'
                                            Text="Edit" />
                                        <asp:LinkButton runat="server" CssClass="sa-link sa-delete"
                                            CommandName="DeleteAddress"
                                            CommandArgument='<%# Eval("AddressId") %>'
                                            CausesValidation="false"
                                            OnClientClick="return confirm('Delete this address?');"
                                            Text="Delete" />
                                        <asp:LinkButton runat="server" CssClass="sa-link sa-default"
                                            CommandName="SetDefault"
                                            CommandArgument='<%# Eval("AddressId") %>'
                                            CausesValidation="false"
                                            Visible='<%# !(bool)Eval("IsDefault") %>'
                                            Text="Set as Default" />
                                    </div>
                                </div>
                            </ItemTemplate>
                        </asp:Repeater>

                    </div>

                    <asp:Label ID="lblAddressMessage" runat="server" Visible="false" EnableViewState="false"
                        CssClass="sa-message" role="status" />

                    <div class="sa-empty" id="saEmpty" runat="server" clientidmode="Static">
                        <svg viewBox="0 0 24 24" aria-hidden="true">
                            <path d="M12 2a7 7 0 0 0-7 7c0 5.2 7 13 7 13s7-7.8 7-13a7 7 0 0 0-7-7z" />
                            <circle cx="12" cy="9" r="2.5" />
                        </svg>
                        <div class="sa-empty-title">No saved addresses</div>
                        <a class="sa-add" href="AddAddress.aspx">
                            <svg viewBox="0 0 24 24" aria-hidden="true">
                                <path d="M11 5h2v6h6v2h-6v6h-2v-6H5v-2h6z" />
                            </svg>
                            Add Address
                        </a>
                    </div>

                </div>
            </div>

        </div>

    </div>

    <%-- The script that lived here faked all three actions: Delete hid the card,
         "Set as Default" moved the pill between cards, and Edit did nothing - a
         reload restored the same two hardcoded cards. All three are postbacks now
         (dbo.Addresses soft-delete, the one-default-per-user switch, and a real
         edit form), so there is no client-side state left to manage, and the
         empty panel is decided by the server. --%>

</asp:Content>
