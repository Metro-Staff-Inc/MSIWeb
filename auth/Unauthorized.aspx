<%@ Page Language="C#" AutoEventWireup="true" CodeFile="Unauthorized.aspx.cs" Inherits="MSI.Web.MSINet.MainMenu" %>

<%@ Register Src="~/Controls/MastHead.ascx" TagName="MastHead" TagPrefix="uc1" %>
<%@ Register Src="~/Controls/MSINetSubHeader.ascx" TagName="MSINetSubHeader" TagPrefix="uc2" %>

<!DOCTYPE html PUBLIC "-//W3C//DTD XHTML 1.0 Transitional//EN" "http://www.w3.org/TR/xhtml1/DTD/xhtml1-transitional.dtd">

<html xmlns="http://www.w3.org/1999/xhtml" >
<head runat="server">
    <title>MSI Web Trax</title>
    <link href="~/includes/MSIMain.css" type="text/css" rel="stylesheet" />
</head>
<body>  <div align="center">
    <form id="form1" runat="server">
        <uc1:MastHead ID="MastHead1" runat="server" />
        &nbsp;&nbsp;<uc2:MSINetSubHeader ID="ctlSubHeader" runat="server" />
        <br />
        <asp:Panel ID="pnlMain" runat="server"  HorizontalAlign="Center" Width="999px">
            <br />
            <asp:Label ID="lblUnauthorized" runat="server" CssClass="MSINetSubHeading" Text="You are not authorized to use this feature of MSI Web Trax."></asp:Label>
            <div style="width: 640px; margin: 18px auto 0 auto; text-align: left; font-family: Verdana, Arial, sans-serif; font-size: 10pt; line-height: 1.5;">
                <p><asp:Label ID="lblDetail" runat="server"></asp:Label></p>
                <p><asp:Label ID="lblNextStep" runat="server"></asp:Label></p>
                <p style="color: #555555;"><asp:Label ID="lblWho" runat="server"></asp:Label></p>
                <p>
                    <asp:HyperLink ID="lnkMainMenu" runat="server" NavigateUrl="~/auth/MainMenu.aspx">Back to the Main Menu</asp:HyperLink>
                    <asp:Literal ID="litSeparator" runat="server" Text="&nbsp;&nbsp;|&nbsp;&nbsp;"></asp:Literal>
                    <asp:HyperLink ID="lnkLogoff" runat="server" NavigateUrl="~/auth/Logoff.aspx">Log off and sign in as someone else</asp:HyperLink>
                </p>
            </div>
        </asp:Panel>
    </form>
 </div>    
</body>
</html>
