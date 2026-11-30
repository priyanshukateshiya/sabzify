<%@ Page Title="Users" Language="C#" MasterPageFile="~/Admin/Admin.Master" AutoEventWireup="true"
    CodeBehind="Users.aspx.cs" Inherits="sabzify.Admin.Users" UnobtrusiveValidationMode="None" ResponseEncoding="utf-8"
    %>

    <asp:Content ID="UsersTitle" ContentPlaceHolderID="TitleContent" runat="server">Users</asp:Content>

    <asp:Content ID="UsersHead" ContentPlaceHolderID="HeadContent" runat="server">
        <%-- Page-scoped styles; every selector starts with .users-page (the one exception reaches the master's main
            area to change its padding). --%>
            <style>
                .users-page .users-header {
                    display: flex;
                    align-items: center;
                    justify-content: space-between;
                    gap: 16px;
                    margin-bottom: 20px;
                }

                .users-page .users-title {
                    margin: 0;
                    font-size: 20px;
                    font-weight: 700;
                    line-height: 1.25;
                    color: #111827;
                }

                .users-page .users-add {
                    display: inline-flex;
                    align-items: center;
                    flex: none;
                    gap: 6px;
                    height: 30px;
                    padding: 0 15px;
                    border-radius: 6px;
                    background: #1B7A3A;
                    font-size: 11px;
                    font-weight: 600;
                    color: #fff;
                    text-decoration: none;
                    white-space: nowrap;
                    transition: background-color .15s ease;
                }

                .users-page .users-add:hover,
                .users-page .users-add:focus {
                    background: #166A32;
                }

                .users-page .users-add svg {
                    width: 11px;
                    height: 11px;
                }

                /* Toolbar -------------------------------------------------------------- */
                .users-page .users-toolbar {
                    display: flex;
                    align-items: center;
                    justify-content: space-between;
                    gap: 12px;
                    margin-bottom: 12px;
                }

                .users-page .users-tools {
                    display: flex;
                    flex-wrap: wrap;
                    gap: 8px;
                }

                /* The search box and status dropdown that replaced the two inert
                   Filter / Sort buttons. Sized to match .tool-btn beside them. */
                .users-page .tool-input {
                    height: 28px;
                    padding: 0 9px;
                    border: 1px solid #E1E6EA;
                    border-radius: 6px;
                    background: #fff;
                    font-size: 12px;
                    color: #1F2A37;
                }

                .users-page input.tool-input {
                    min-width: 220px;
                }

                .users-page .tool-btn {
                    display: inline-flex;
                    align-items: center;
                    gap: 5px;
                    height: 28px;
                    padding: 0 11px;
                    border: 1px solid #E1E6EA;
                    border-radius: 6px;
                    background: #fff;
                    font-family: inherit;
                    font-size: 10.5px;
                    color: #374151;
                    cursor: pointer;
                    transition: border-color .15s ease;
                }

                .users-page .tool-btn:hover,
                .users-page .tool-btn:focus {
                    border-color: #1B7A3A;
                }

                .users-page .tool-btn svg {
                    width: 11px;
                    height: 11px;
                    color: #6B7280;
                }

                .users-page .users-count {
                    font-size: 10.5px;
                    color: #6B7280;
                    white-space: nowrap;
                }

                /* Table card ----------------------------------------------------------- */
                .users-page .users-card {
                    overflow: hidden;
                    border: 1px solid #EDF1F5;
                    border-radius: 9px;
                    background: #fff;
                    box-shadow: 0 1px 3px rgba(17, 24, 39, .04);
                }

                .users-page .users-table-wrap {
                    width: 100%;
                }

                .users-page .users-table {
                    width: 100%;
                    border-collapse: collapse;
                }

                .users-page .users-table th {
                    padding: 10px 14px;
                    border-bottom: 1px solid #EDF1F5;
                    background: #F7F9F4;
                    font-size: 9.5px;
                    font-weight: 600;
                    text-align: left;
                    color: #6B7280;
                    white-space: nowrap;
                }

                .users-page .users-table td {
                    padding: 12px 14px;
                    border-bottom: 1px solid #F3F5F1;
                    font-size: 10.5px;
                    vertical-align: middle;
                    white-space: nowrap;
                }

                .users-page .users-table tbody tr:last-child td {
                    border-bottom: 0;
                }

                .users-page .users-table .col-check {
                    width: 40px;
                    padding-right: 0;
                }

                /* Wide enough for the inline confirm, so opening it never shifts the
           other columns. */
                .users-page .users-table .col-action {
                    width: 180px;
                    text-align: right;
                }

                .users-page .users-table input[type="checkbox"] {
                    display: block;
                    width: 13px;
                    height: 13px;
                    margin: 0;
                    accent-color: #1B7A3A;
                    cursor: pointer;
                }

                .users-page .user-name {
                    font-size: 11px;
                    font-weight: 600;
                    color: #111827;
                }

                .users-page .user-muted {
                    color: #6B7280;
                }

                .users-page .pill {
                    display: inline-block;
                    padding: 3px 9px;
                    border-radius: 999px;
                    font-size: 9px;
                    font-weight: 600;
                    line-height: 1.3;
                }

                .users-page .pill-active {
                    background: #DFF5E3;
                    color: #1B7A3A;
                }

                .users-page .pill-blocked {
                    background: #EDEFF2;
                    color: #6B7280;
                }

                /* Block / Unblock and the inline confirm ------------------------------- */
                .users-page .act-btn {
                    height: 24px;
                    padding: 0 12px;
                    border: 1px solid;
                    border-radius: 5px;
                    background: #fff;
                    font-family: inherit;
                    font-size: 9.5px;
                    font-weight: 600;
                    cursor: pointer;
                    transition: background-color .15s ease;
                }

                .users-page .act-block {
                    border-color: #E8B4B4;
                    color: #C0392B;
                }

                .users-page .act-block:hover,
                .users-page .act-block:focus {
                    background: #FDF3F3;
                }

                .users-page .act-unblock {
                    border-color: #B9D9BE;
                    color: #1B7A3A;
                }

                .users-page .act-unblock:hover,
                .users-page .act-unblock:focus {
                    background: #F2F9F3;
                }

                .users-page .act-confirm {
                    display: none;
                    align-items: center;
                    justify-content: flex-end;
                    gap: 6px;
                }

                .users-page tr.is-confirming .act-confirm {
                    display: inline-flex;
                }

                .users-page tr.is-confirming .act-toggle {
                    display: none;
                }

                .users-page .act-question {
                    font-size: 9.5px;
                    font-weight: 600;
                    color: #374151;
                }

                .users-page .act-yes,
                .users-page .act-no {
                    height: 22px;
                    padding: 0 9px;
                    border-radius: 5px;
                    font-family: inherit;
                    font-size: 9.5px;
                    font-weight: 600;
                    cursor: pointer;
                }

                .users-page .act-yes {
                    border: 1px solid #1B7A3A;
                    background: #1B7A3A;
                    color: #fff;
                }

                .users-page .act-yes:hover,
                .users-page .act-yes:focus {
                    background: #166A32;
                }

                .users-page .act-no {
                    border: 1px solid #E1E6EA;
                    background: #fff;
                    color: #374151;
                }

                .users-page .act-no:hover,
                .users-page .act-no:focus {
                    background: #F1F5F2;
                }

                @media screen and (max-width: 900px) {

                    .users-page .users-header,
                    .users-page .users-toolbar {
                        flex-direction: column;
                        align-items: flex-start;
                    }
                }

                @media screen and (max-width: 700px) {
                    .users-page .users-table-wrap {
                        overflow-x: auto;
                    }

                    .users-page .users-table {
                        min-width: 760px;
                    }
                }

                @media screen and (max-width: 480px) {
                    .admin-shell .adm-main:has(> .users-page) {
                        padding: 18px 14px;
                    }
                }
            </style>
    </asp:Content>

    <asp:Content ID="UsersBody" ContentPlaceHolderID="AdminContent" runat="server">
        <div class="users-page">

            <div class="users-header">
                <h1 class="users-title">User Management</h1>
                <a class="users-add" href="AddUser.aspx">
                    <svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round"
                        aria-hidden="true">
                        <line x1="12" y1="5" x2="12" y2="19" />
                        <line x1="5" y1="12" x2="19" y2="12" />
                    </svg>
                    Add User
                </a>
            </div>

            <%-- The Filter and Sort buttons here were type="button" with no
                 handler and no script - decoration. They are a real search box and
                 status filter now, both applied in SQL. --%>
            <div class="users-toolbar">
                <div class="users-tools">
                    <asp:TextBox ID="txtSearch" runat="server" CssClass="tool-input" MaxLength="100"
                        placeholder="Search name, email or mobile" />
                    <asp:DropDownList ID="ddlStatus" runat="server" CssClass="tool-input">
                        <asp:ListItem Value="" Text="All statuses" />
                        <asp:ListItem Value="active" Text="Active only" />
                        <asp:ListItem Value="blocked" Text="Blocked only" />
                    </asp:DropDownList>
                    <asp:Button ID="btnSearch" runat="server" CssClass="tool-btn" Text="Search"
                        CausesValidation="false" OnClick="btnSearch_Click" />
                </div>
                <span class="users-count"><asp:Literal ID="litCount" runat="server" /></span>
            </div>

            <div class="users-card">
                <div class="users-table-wrap">
                    <table class="users-table">
                        <thead>
                            <tr>
                                <th scope="col">Name</th>
                                <th scope="col">Email</th>
                                <th scope="col">Mobile</th>
                                <th scope="col">City</th>
                                <th scope="col">Status</th>
                                <th scope="col" class="col-action">Action</th>
                            </tr>
                        </thead>
                        <%-- Two hardcoded rows, "Kiran Patel" and "Rakesh Sheth",
                             neither of whom was a registered account. Real rows from
                             dbo.Users now, and Block/Unblock writes Users.IsActive
                             instead of recolouring a pill. --%>
                        <tbody>
                            <asp:Repeater ID="rptUsers" runat="server" OnItemCommand="rptUsers_ItemCommand">
                                <ItemTemplate>
                                    <tr>
                                        <td class="user-name"><%# Server.HtmlEncode(Eval("DisplayName").ToString()) %></td>
                                        <td class="user-muted"><%# Server.HtmlEncode(Eval("Email").ToString()) %></td>
                                        <td class="user-muted"><%# Server.HtmlEncode(Eval("Mobile").ToString()) %></td>
                                        <td class="user-muted"><%# Server.HtmlEncode(Convert.ToString(Eval("City"))) %></td>
                                        <td>
                                            <span class='<%# (bool)Eval("IsActive") ? "pill pill-active" : "pill pill-blocked" %>'>
                                                <%# (bool)Eval("IsActive") ? "Active" : "Blocked" %>
                                            </span>
                                        </td>
                                        <td class="col-action">
                                            <%-- OnClientClick's inner quotes are &#39; because the
                                                 attribute is delimited with ' - a literal ' inside it
                                                 would close the attribute and break the tag. An
                                                 ASP.NET comment must stay OUTSIDE the server tag
                                                 too; between attributes it is a parse error.
                                                 (Spelled out rather than shown: these comments do
                                                 not nest, so writing the delimiters here would end
                                                 this comment early and leak the rest onto the page
                                                 - which is exactly what used to happen.) --%>
                                            <asp:LinkButton runat="server"
                                                CssClass='<%# (bool)Eval("IsActive") ? "act-btn act-toggle act-block" : "act-btn act-toggle act-unblock" %>'
                                                CommandName="ToggleActive"
                                                CommandArgument='<%# Eval("UserId") %>'
                                                CausesValidation="false"
                                                OnClientClick='<%# (bool)Eval("IsActive") ? "return confirm(&#39;Block this user?&#39;);" : "return confirm(&#39;Unblock this user?&#39;);" %>'
                                                Text='<%# (bool)Eval("IsActive") ? "Block" : "Unblock" %>' />
                                        </td>
                                    </tr>
                                </ItemTemplate>
                            </asp:Repeater>
                            <asp:PlaceHolder ID="phNoUsers" runat="server" Visible="false">
                                <tr><td colspan="6" style="text-align:center; padding:20px;">No users match that search.</td></tr>
                            </asp:PlaceHolder>
                        </tbody>
                    </table>
                </div>
            </div>

        </div>

        <%-- The script that was here relabelled the row's status pill and the
             button on click and wrote nothing: a reload showed the user active
             again. Block and Unblock are postbacks now that write Users.IsActive,
             and the confirmation is a confirm() on the button itself. --%>
    </asp:Content>