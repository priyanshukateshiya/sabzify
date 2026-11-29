<%@ Page Title="Your Wishlist" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Wishlist.aspx.cs" Inherits="sabzify.Wishlist" UnobtrusiveValidationMode="None" ResponseEncoding="utf-8" %>
<%@ Register Src="~/AccountSidebar.ascx" TagPrefix="uc" TagName="AccountSidebar" %>

<asp:Content ID="WishlistContent" ContentPlaceHolderID="MainContent" runat="server">

    <style>
        .site-main:has(.acct-page) {
            background: #F3F7EC;
        }

        /* Page header ------------------------------------------------------ */
        .acct-page h1.wl-title {
            margin: 0 0 6px;
            font-size: 24px;
            font-weight: 700;
            color: #111827;
        }

        .acct-page .wl-sub {
            margin: 0;
            font-size: 13px;
            color: #6B7280;
        }

        .acct-page .wl-head {
            margin-bottom: 22px;
        }

        /* Product grid inside right content panel -------------------------- */
        .acct-page .wl-grid {
            display: grid;
            grid-template-columns: repeat(3, 1fr);
            gap: 16px;
        }

        .acct-page .wl-card {
            display: flex;
            flex-direction: column;
            padding-bottom: 12px;
            border: 1px solid #EDEFEA;
            border-radius: 10px;
            background: #FFFFFF;
            box-shadow: 0 1px 3px rgba(17, 24, 39, .06);
            transition: opacity .25s ease, transform .25s ease;
        }

        .acct-page .wl-card.is-leaving {
            opacity: 0;
            transform: scale(.96);
        }

        .acct-page .wl-media {
            position: relative;
            height: 140px;
            overflow: hidden;
            border-radius: 10px 10px 0 0;
            background: #F4F6F2;
        }

        .acct-page .wl-media img {
            display: block;
            width: 100%;
            height: 100%;
            object-fit: cover;
        }

        .acct-page .wl-badge {
            position: absolute;
            top: 8px;
            left: 8px;
            padding: 3px 9px;
            border-radius: 999px;
            background: #DFF3E2;
            color: #1B6E2A;
            font-size: 10px;
            font-weight: 600;
        }

        .acct-page .wl-body {
            padding: 12px 12px 0;
        }

        .acct-page .wl-name {
            min-height: 34px;
            font-size: 13.5px;
            font-weight: 600;
            line-height: 1.3;
            color: #111827;
        }

        .acct-page .wl-unit {
            margin-top: 3px;
            font-size: 11px;
            color: #6B7280;
        }

        .acct-page .wl-price {
            margin-top: 8px;
            font-size: 15px;
            font-weight: 700;
            color: #1B6E2A;
        }

        .acct-page .wl-actions {
            display: flex;
            gap: 8px;
            margin-top: auto;
            padding: 12px 12px 0;
        }

        .acct-page .wl-move {
            display: inline-flex;
            align-items: center;
            justify-content: center;
            gap: 5px;
            flex: 1 1 auto;
            height: 32px;
            padding: 0 10px;
            border: none;
            border-radius: 6px;
            background: #1B6E2A;
            color: #FFFFFF;
            font-family: inherit;
            font-size: 11px;
            font-weight: 600;
            cursor: pointer;
            transition: background .15s ease;
        }

        .acct-page .wl-move:hover {
            background: #155A22;
        }

        .acct-page .wl-move svg {
            flex: none;
            width: 13px;
            height: 13px;
            fill: #FFFFFF;
        }

        .acct-page .wl-remove {
            flex: none;
            height: 32px;
            padding: 0 10px;
            border: 1px solid #E1E6EA;
            border-radius: 6px;
            background: #FFFFFF;
            color: #6B7280;
            font-family: inherit;
            font-size: 11px;
            cursor: pointer;
            transition: background .15s ease, color .15s ease, border-color .15s ease;
        }

        .acct-page .wl-remove:hover {
            border-color: #E8B4B4;
            background: #FDF3F3;
            color: #C0392B;
        }

        /* Empty state ------------------------------------------------------ */
        .acct-page .wl-empty {
            display: none;
            padding: 56px 20px;
            border: 1px dashed #D8DED4;
            border-radius: 12px;
            background: #FFFFFF;
            text-align: center;
        }

        /* Server-side result line for a move or a remove. */
        .acct-page .wl-message {
            display: block;
            margin: 0 0 14px;
            padding: 10px 12px;
            border-radius: 8px;
            font-size: 13px;
        }

        .acct-page .wl-message--ok {
            background: #E8F5E9;
            border: 1px solid #C8E6C9;
            color: #2E7D32;
        }

        .acct-page .wl-message--err {
            background: #FFEBEE;
            border: 1px solid #FFCDD2;
            color: #C62828;
        }

        .acct-page .wl-empty.is-shown {
            display: block;
        }

        .acct-page .wl-empty svg {
            width: 44px;
            height: 44px;
            fill: #9CA3AF;
        }

        .acct-page .wl-empty-title {
            margin-top: 12px;
            font-size: 17px;
            font-weight: 600;
            color: #111827;
        }

        .acct-page .wl-empty-text {
            margin-top: 4px;
            font-size: 12px;
            color: #6B7280;
        }

        .acct-page .wl-browse {
            display: inline-block;
            margin-top: 16px;
            padding: 0 18px;
            border-radius: 6px;
            background: #1B6E2A;
            color: #FFFFFF;
            font-size: 12px;
            font-weight: 600;
            line-height: 34px;
            text-decoration: none;
        }

        .acct-page .wl-browse:hover {
            background: #155A22;
            color: #FFFFFF;
        }

        /* Toast ------------------------------------------------------------ */
        .acct-page .wl-toast {
            position: fixed;
            right: 20px;
            bottom: 20px;
            z-index: 50;
            padding: 9px 14px;
            border-radius: 6px;
            background: #1B6E2A;
            color: #FFFFFF;
            font-size: 12px;
            opacity: 0;
            pointer-events: none;
            transition: opacity .2s ease;
        }

        .acct-page .wl-toast.is-shown {
            opacity: 1;
        }

        @media (max-width: 900px) {
            .acct-page .wl-grid {
                grid-template-columns: repeat(2, 1fr);
            }
        }

        @media (max-width: 540px) {
            .acct-page .wl-grid {
                grid-template-columns: 1fr;
            }
        }
    </style>

    <div class="acct-page">

        <div class="pf-cols">

            <uc:AccountSidebar runat="server" ID="acctSidebar" ActivePage="Wishlist" />

            <div class="pf-main">

                <div class="wl-head">
                    <h1 class="wl-title">Your Wishlist</h1>
                    <p class="wl-sub">Fresh picks waiting for you.</p>
                </div>

                <%-- Four hardcoded cards - Farm Fresh Tomatoes, Carrots, Palak and
                     Brinjal - none of which matched a row in the catalogue, shown to
                     every visitor. The page declared no server controls at all. It
                     reads dbo.WishlistItems joined to the live catalogue now. --%>
                <div class="wl-grid" id="wlGrid" runat="server" clientidmode="Static">

                    <asp:Repeater ID="rptWishlist" runat="server" OnItemCommand="rptWishlist_ItemCommand">
                        <ItemTemplate>
                            <div class="wl-card">
                                <div class="wl-media">
                                    <img src='<%# ResolveUrl("~/" + Eval("ImageUrl")) %>' alt='<%# Server.HtmlEncode(Eval("ProductName").ToString()) %>' />
                                    <%# BadgeMarkup(Container.DataItem) %>
                                </div>
                                <div class="wl-body">
                                    <div class="wl-name"><%# Server.HtmlEncode(Eval("ProductName").ToString()) %></div>
                                    <div class="wl-unit"><%# Server.HtmlEncode(Eval("Unit").ToString()) %></div>
                                    <div class="wl-price">&#8377;<%# Eval("Price", "{0:0.##}") %></div>
                                </div>
                                <div class="wl-actions">
                                    <%-- Both buttons were type="button" with a script that only
                                         removed the card from the DOM. They post back now: one
                                         writes a dbo.CartItems row, the other deletes the
                                         wishlist row. --%>
                                    <asp:LinkButton runat="server" CssClass="wl-move"
                                        CommandName="MoveToCart"
                                        CommandArgument='<%# Eval("ProductId") %>'
                                        CausesValidation="false"
                                        Enabled='<%# ((CartLine)Container.DataItem).IsAvailable %>'>
                                        <svg viewBox="0 0 24 24" aria-hidden="true">
                                            <path d="M7 18a2 2 0 1 0 0 4 2 2 0 0 0 0-4zm10 0a2 2 0 1 0 0 4 2 2 0 0 0 0-4zM2 3h2.2l2.5 11.2a2 2 0 0 0 2 1.6h8.4a2 2 0 0 0 2-1.5L21 7H6.3l-.5-2.2A2 2 0 0 0 3.9 3H2z" />
                                        </svg>
                                        <%# ((CartLine)Container.DataItem).IsAvailable ? "Move to Cart" : "Unavailable" %>
                                    </asp:LinkButton>
                                    <asp:LinkButton runat="server" CssClass="wl-remove"
                                        CommandName="RemoveItem"
                                        CommandArgument='<%# Eval("ProductId") %>'
                                        CausesValidation="false"
                                        Text="Remove" />
                                </div>
                            </div>
                        </ItemTemplate>
                    </asp:Repeater>

                </div>

                <asp:Label ID="lblWishlistMessage" runat="server" Visible="false" EnableViewState="false"
                    CssClass="wl-message" role="status" />

                <div class="wl-empty" id="wlEmpty" runat="server" clientidmode="Static">
                    <svg viewBox="0 0 24 24" aria-hidden="true">
                        <path d="M12 20.5 4.2 13a4.8 4.8 0 0 1 0-6.8 4.8 4.8 0 0 1 6.8 0l1 1 1-1a4.8 4.8 0 0 1 6.8 0 4.8 4.8 0 0 1 0 6.8z" />
                    </svg>
                    <div class="wl-empty-title">Your wishlist is empty</div>
                    <div class="wl-empty-text">Browse vegetables to add your favourites.</div>
                    <a class="wl-browse" href="Vegetables.aspx">Browse Vegetables</a>
                </div>

                <%-- The toast is raised by the server after a successful move,
                     rather than fired by a click that moved nothing. --%>
                <div class="wl-toast" id="wlToast" runat="server" clientidmode="Static" visible="false">Moved to cart</div>

            </div>

        </div>

    </div>

    <%-- The script that lived here removed a card from the DOM and showed a
         "Moved to cart" toast without moving anything: a reload brought all four
         cards back. Both actions are postbacks now - LinkButtons that write to
         dbo.CartItems and dbo.WishlistItems - so there is no client-side list
         state left to keep in sync, and the empty panel is decided by the
         server. --%>

</asp:Content>
