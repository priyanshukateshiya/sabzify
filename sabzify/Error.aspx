<%@ Page Title="Something went wrong" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="Error.aspx.cs" Inherits="sabzify.ErrorPage" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

    <%-- Styles live here rather than in Site.css because they are used by this
         page and NotFound.aspx only, and Site.Master already sets the precedent
         for a page-scoped block. --%>
    <style>
        .err-page {
            max-width: 560px;
            margin: 72px auto 96px;
            text-align: center;
        }

        .err-code {
            margin: 0;
            font-size: 64px;
            font-weight: 700;
            line-height: 1;
            color: var(--sabz-green-600, #2E7D32);
            letter-spacing: -.02em;
        }

        .err-title {
            margin: 14px 0 0;
            font-size: 22px;
            font-weight: 700;
            color: var(--sabz-ink-900, #1A2B20);
        }

        .err-text {
            margin: 12px 0 0;
            font-size: 14px;
            line-height: 1.6;
            color: var(--sabz-muted, #6b7280);
        }

        .err-actions {
            display: flex;
            gap: 12px;
            justify-content: center;
            margin-top: 26px;
        }

        .err-ref {
            margin: 24px 0 0;
            font-size: 12px;
            color: var(--sabz-muted, #6b7280);
        }

        .err-ref code {
            padding: 2px 6px;
            border-radius: 4px;
            background: #F1F5F2;
            font-size: 12px;
            color: var(--sabz-ink-900, #1A2B20);
        }
    </style>

    <div class="shell">
        <div class="err-page">

            <p class="err-code">Oops</p>
            <h1 class="err-title">Something went wrong at our end</h1>
            <p class="err-text">
                We could not finish what you asked for. Nothing you had entered has been
                charged or confirmed. Please try again in a moment &#8212; if it keeps
                happening, quote the reference below when you tell us about it.
            </p>

            <div class="err-actions">
                <a class="btn btn-leaf" runat="server" href="~/">Back to home</a>
                <a class="btn btn-white" runat="server" href="~/Vegetables.aspx">Browse vegetables</a>
            </div>

            <%-- The reference is the only thing this page says about the failure.
                 The exception itself goes to App_Data\errors.log, never to the
                 browser: a stack trace names internal paths, SQL and sometimes
                 data belonging to other people. --%>
            <asp:PlaceHolder ID="phReference" runat="server" Visible="false">
                <p class="err-ref">
                    Reference <code><asp:Literal ID="litReference" runat="server" /></code>
                </p>
            </asp:PlaceHolder>

        </div>
    </div>

</asp:Content>
