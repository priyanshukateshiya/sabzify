<%@ Control Language="C#" AutoEventWireup="true" CodeBehind="AccountSidebar.ascx.cs" Inherits="sabzify.AccountSidebar" %>
<%--
    The "My Account" sidebar: the member card and the account navigation.

    This markup existed FIVE times, byte for byte, in Profile.aspx,
    MyOrders.aspx, Wishlist.aspx, SavedAddresses.aspx and PaymentMethods.aspx -
    62 lines each, differing only in which link carried is-active. Adding a
    sixth account page meant copying it again, and every change to the nav - a
    new entry, a renamed label, a corrected icon - had to be made in five files
    or the pages would silently disagree with each other.

    It is one file now. Each page states which entry is current:

        <uc:AccountSidebar runat="server" ActivePage="Wishlist" />

    The rendered HTML is unchanged, which is the point: this is deduplication,
    not a redesign.
--%>
<div class="pf-side">

    <div class="pf-card pf-user">
        <div class="pf-avatar<%= AvatarClass %>" style="<%= AvatarStyle %>"><span class="pf-initials"><%: AvatarInitials %></span></div>
        <div>
            <div class="pf-user-name"><%: CurrentUserName %></div>
            <div class="pf-user-place">
                <svg viewBox="0 0 24 24" aria-hidden="true">
                    <path d="M12 2a7 7 0 0 0-7 7c0 5.2 7 13 7 13s7-7.8 7-13a7 7 0 0 0-7-7zm0 9.5A2.5 2.5 0 1 1 12 6.5a2.5 2.5 0 0 1 0 5z" />
                </svg>
                <%: CurrentUserLocation %>
            </div>
        </div>
    </div>

    <div class="pf-card pf-nav">
        <div class="pf-nav-heading">My Account</div>
        <div class="pf-nav-list">
            <a class="pf-nav-item<%= ActiveClass(AccountPage.Profile) %>" href="Profile.aspx">
                <svg viewBox="0 0 24 24" aria-hidden="true">
                    <path d="M12 12a5 5 0 1 0 0-10 5 5 0 0 0 0 10zm0 2c-4.4 0-8 2.2-8 5v1h16v-1c0-2.8-3.6-5-8-5z" />
                </svg>
                Profile Information
            </a>
            <a class="pf-nav-item<%= ActiveClass(AccountPage.Orders) %>" href="MyOrders.aspx">
                <svg viewBox="0 0 24 24" aria-hidden="true">
                    <path d="M4 4h16v3H4zm1 5h14v11H5zm3 3v1.6h8V12zm0 4v1.6h5V16z" />
                </svg>
                My Orders
            </a>
            <a class="pf-nav-item<%= ActiveClass(AccountPage.Wishlist) %>" href="Wishlist.aspx">
                <svg viewBox="0 0 24 24" aria-hidden="true">
                    <path d="M12 20.5 4.2 13a4.8 4.8 0 0 1 0-6.8 4.8 4.8 0 0 1 6.8 0l1 1 1-1a4.8 4.8 0 0 1 6.8 0 4.8 4.8 0 0 1 0 6.8z" />
                </svg>
                Wishlist
            </a>
            <a class="pf-nav-item<%= ActiveClass(AccountPage.Addresses) %>" href="SavedAddresses.aspx">
                <svg viewBox="0 0 24 24" aria-hidden="true">
                    <path d="M12 2a7 7 0 0 0-7 7c0 5.2 7 13 7 13s7-7.8 7-13a7 7 0 0 0-7-7zm0 9.5A2.5 2.5 0 1 1 12 6.5a2.5 2.5 0 0 1 0 5z" />
                </svg>
                Saved Addresses
            </a>
            <a class="pf-nav-item<%= ActiveClass(AccountPage.Payments) %>" href="PaymentMethods.aspx">
                <svg viewBox="0 0 24 24" aria-hidden="true">
                    <path d="M3 5h18a1 1 0 0 1 1 1v3H2V6a1 1 0 0 1 1-1zM2 11h20v7a1 1 0 0 1-1 1H3a1 1 0 0 1-1-1v-7zm3 4v2h5v-2H5z" />
                </svg>
                Payment Methods
            </a>
        </div>

        <div class="pf-nav-divider"></div>

        <a class="pf-nav-item pf-nav-item--logout" href="Logout.aspx">
            <svg viewBox="0 0 24 24" aria-hidden="true">
                <path d="M10 3H5a2 2 0 0 0-2 2v14a2 2 0 0 0 2 2h5v-2H5V5h5zm6.6 4L15.2 8.4 17.8 11H9v2h8.8l-2.6 2.6L16.6 17 21.6 12z" />
            </svg>
            Logout
        </a>
    </div>

</div>
