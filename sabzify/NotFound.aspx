<%@ Page Title="Page not found" Language="C#" MasterPageFile="~/Site.Master" AutoEventWireup="true" CodeBehind="NotFound.aspx.cs" Inherits="sabzify.NotFound" %>

<asp:Content ID="BodyContent" ContentPlaceHolderID="MainContent" runat="server">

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
    </style>

    <div class="shell">
        <div class="err-page">

            <p class="err-code">404</p>
            <h1 class="err-title">We could not find that page</h1>
            <p class="err-text">
                The link may be out of date, or the page may have been renamed. The
                catalogue is still right where you left it.
            </p>

            <div class="err-actions">
                <a class="btn btn-leaf" runat="server" href="~/">Back to home</a>
                <a class="btn btn-white" runat="server" href="~/Vegetables.aspx">Browse vegetables</a>
            </div>

        </div>
    </div>

</asp:Content>
