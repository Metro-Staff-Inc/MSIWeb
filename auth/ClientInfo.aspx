<%@ Page Language="C#" AutoEventWireup="true" MaintainScrollPositionOnPostBack="true" CodeFile="ClientInfo.aspx.cs" Inherits="MSI.Web.MSINet.ClientInfo" %>

<%@ Register Src="~/Controls/MSINetSectionHeader.ascx" TagName="MSINetSectionHeader"
    TagPrefix="uc4" %>
<%@ Register Src="~/Controls/MSINetMainMenu.ascx" TagName="MSINetMainMenu" TagPrefix="uc3" %>
<%@ Register Src="~/Controls/MastHead.ascx" TagName="MastHead" TagPrefix="uc1" %>
<%@ Register Src="~/Controls/MSINetSubHeader.ascx" TagName="MSINetSubHeader" TagPrefix="uc2" %>

<!DOCTYPE html PUBLIC "-//W3C//DTD XHTML 1.0 Transitional//EN" "http://www.w3.org/TR/xhtml1/DTD/xhtml1-transitional.dtd">

<html xmlns="http://www.w3.org/1999/xhtml">
<head id="Head1" runat="server">
    <title>MSI Web Trax</title>
    <link href="~/includes/MSIMain.css" type="text/css" rel="stylesheet" />
    <style type="text/css">
        .cs-box { width: 760px; text-align: left; border: 1px solid #999; padding: 10px 14px; margin: 10px auto; background: #f7f7f7; font-family: Verdana, Arial, sans-serif; font-size: 10pt; }
        .cs-box h3 { margin: 0 0 8px 0; font-size: 11pt; color: #003366; }
        .cs-box td { padding: 3px 6px 3px 0; vertical-align: middle; }
        .cs-label { width: 170px; }
        .cs-msg-ok { color: #006600; font-weight: bold; }
        .cs-msg-err { color: #aa0000; font-weight: bold; }
        .cs-note { color: #555; font-size: 9pt; }
        /* Result message: a box in the middle of the window, over a dimmed page. It stays put when the page is scrolled. */
        .cs-overlay { position: fixed; top: 0; left: 0; width: 100%; height: 100%; background: rgba(0, 0, 0, 0.45); z-index: 1000; }
        .cs-modal { position: fixed; top: 50%; left: 50%; -ms-transform: translate(-50%, -50%); transform: translate(-50%, -50%);
                    min-width: 280px; max-width: 520px; background: #fff; border: 2px solid #003366; padding: 22px 28px;
                    text-align: center; font-family: Verdana, Arial, sans-serif; font-size: 10pt; box-shadow: 0 4px 18px rgba(0, 0, 0, 0.4); }
        .cs-modal input { margin-top: 16px; min-width: 80px; padding: 4px 10px; }
    </style>
</head>
<body><div align="center">
    <form id="form1" runat="server">
    <div>
    <uc1:MastHead ID="MastHead1" runat="server" />
    </div>
        <br />
        <uc2:MSINetSubHeader ID="ctlSubHeader" runat="server" />
        <br />
        <uc3:MSINetMainMenu ID="ctlMainMenu" runat="server" SelectedSection="ClientInfo"/>

        <uc4:MSINetSectionHeader ID="ctlSectionHead" runat="server" SectionHeader="ClientInfo" />
        <br />

        <div class="cs-box">
            <h3>Client</h3>
            <asp:DropDownList ID="ddlClient" runat="server" AutoPostBack="true" OnSelectedIndexChanged="ddlClient_SelectedIndexChanged"></asp:DropDownList>
            <span class="cs-note">&nbsp;Pick a client to change it, or the first entry to add a new one. Inactive clients are listed too.</span>
        </div>

        <asp:Panel ID="pnlModal" runat="server" Visible="false" EnableViewState="false" CssClass="cs-overlay" onclick="if (event.target === this) { this.style.display = 'none'; }">
            <div class="cs-modal">
                <asp:Label ID="lblMessage" runat="server" EnableViewState="false"></asp:Label>
                <br />
                <input type="button" value="OK" autofocus="autofocus" onclick="this.parentNode.parentNode.style.display='none';" />
            </div>
        </asp:Panel>

        <asp:Panel ID="pnlNew" runat="server" CssClass="cs-box" Visible="false">
            <h3>Add a new client</h3>
            <table>
                <tr><td class="cs-label">Client ID:</td>
                    <td><asp:TextBox ID="txtNewId" runat="server" Width="70px" MaxLength="6"></asp:TextBox>
                        <span class="cs-note">Suggested next free number. Change it only if you need a specific ID.</span></td></tr>
                <tr><td class="cs-label">Client name:</td>
                    <td><asp:TextBox ID="txtNewName" runat="server" Width="320px" MaxLength="200"></asp:TextBox></td></tr>
                <tr><td class="cs-label">Badge prefix letter:</td>
                    <td><asp:TextBox ID="txtNewPrefix" runat="server" Width="30px" MaxLength="1" Text="T"></asp:TextBox>
                        <span class="cs-note">First letter of the badge number, before the office letter.</span></td></tr>
                <tr><td class="cs-label">Copy settings from:</td>
                    <td><asp:DropDownList ID="ddlTemplate" runat="server"></asp:DropDownList>
                        <span class="cs-note"><br />Every preference and hidden setting is copied from this client. Change them afterwards under Set client preferences.</span></td></tr>
                <tr><td></td><td><asp:Button ID="btnCreate" runat="server" Text="Create client" OnClick="btnCreate_Click" /></td></tr>
            </table>
        </asp:Panel>

        <asp:Panel ID="pnlEdit" runat="server" Visible="false">
            <div class="cs-box">
                <h3>Client details</h3>
                <table>
                    <tr><td class="cs-label">Client ID:</td><td><asp:Label ID="lblClientId" runat="server"></asp:Label></td></tr>
                    <tr><td class="cs-label">Client name:</td>
                        <td><asp:TextBox ID="txtName" runat="server" Width="320px" MaxLength="200"></asp:TextBox></td></tr>
                    <tr><td class="cs-label">Badge prefix letter:</td>
                        <td><asp:TextBox ID="txtPrefix" runat="server" Width="30px" MaxLength="1"></asp:TextBox>
                            <span class="cs-note">Changing this changes every badge number shown for this client.</span></td></tr>
                    <tr><td class="cs-label">Active:</td><td><asp:CheckBox ID="chkActive" runat="server" /></td></tr>
                    <tr><td></td><td><asp:Button ID="btnSaveClient" runat="server" Text="Save client details" OnClick="btnSaveClient_Click" /></td></tr>
                </table>
            </div>

            <div class="cs-box">
                <h3>Primary location</h3>
                <asp:Label ID="lblLocationStatus" runat="server" CssClass="cs-note"></asp:Label>
                <table>
                    <tr><td class="cs-label">Location name:</td>
                        <td><asp:TextBox ID="txtLocName" runat="server" Width="320px" MaxLength="150"></asp:TextBox></td></tr>
                    <tr><td class="cs-label">Address:</td>
                        <td><asp:TextBox ID="txtLocAddr1" runat="server" Width="320px" MaxLength="250"></asp:TextBox></td></tr>
                    <tr><td class="cs-label">Address line 2:</td>
                        <td><asp:TextBox ID="txtLocAddr2" runat="server" Width="320px" MaxLength="250"></asp:TextBox></td></tr>
                    <tr><td class="cs-label">City / State / Zip:</td>
                        <td><asp:TextBox ID="txtLocCity" runat="server" Width="170px" MaxLength="150"></asp:TextBox>
                            <asp:TextBox ID="txtLocState" runat="server" Width="30px" MaxLength="2"></asp:TextBox>
                            <asp:TextBox ID="txtLocZip" runat="server" Width="50px" MaxLength="5"></asp:TextBox>
                            - <asp:TextBox ID="txtLocZip4" runat="server" Width="40px" MaxLength="4"></asp:TextBox></td></tr>
                    <tr><td class="cs-label">Phone:</td>
                        <td>( <asp:TextBox ID="txtLocPhoneArea" runat="server" Width="35px" MaxLength="3"></asp:TextBox> )
                            <asp:TextBox ID="txtLocPhonePrefix" runat="server" Width="35px" MaxLength="3"></asp:TextBox>
                            - <asp:TextBox ID="txtLocPhoneLast4" runat="server" Width="45px" MaxLength="4"></asp:TextBox></td></tr>
                    <tr><td></td><td><asp:Button ID="btnSaveLocation" runat="server" Text="Save location" OnClick="btnSaveLocation_Click" /></td></tr>
                </table>
            </div>

            <div class="cs-box">
                <h3>Billing multiplier</h3>
                <asp:Label ID="lblMultiplierStatus" runat="server" CssClass="cs-note"></asp:Label>
                <table>
                    <tr><td class="cs-label">Regular multiplier:</td>
                        <td><asp:TextBox ID="txtMultiplier" runat="server" Width="70px" MaxLength="8"></asp:TextBox>
                            <span class="cs-note">Bill rate = pay rate x this. Example: 1.28</span></td></tr>
                    <tr><td class="cs-label">Overtime multiplier:</td>
                        <td><asp:TextBox ID="txtOtMultiplier" runat="server" Width="70px" MaxLength="8"></asp:TextBox>
                            <span class="cs-note">OT bill rate = pay rate x this x 1.5</span></td></tr>
                    <tr id="rowMultiplierEffective" runat="server"><td class="cs-label">Effective from:</td>
                        <td><asp:TextBox ID="txtMultiplierEffective" runat="server" Width="90px" MaxLength="10"></asp:TextBox>
                            <span class="cs-note">mm/dd/yyyy. Only used the first time a multiplier is saved.</span></td></tr>
                    <tr><td></td><td><asp:Button ID="btnSaveMultiplier" runat="server" Text="Save multiplier" OnClick="btnSaveMultiplier_Click" /></td></tr>
                </table>

                <br /><b>Employees with their own multiplier</b>
                <span class="cs-note"><br />These replace the client multiplier for that person on invoices and the Daily Labor Report.</span>
                <asp:GridView ID="gvOverrides" runat="server" AutoGenerateColumns="false" DataKeyNames="client_multiplier_override_id"
                    OnRowCommand="gvOverrides_RowCommand" CellPadding="4" GridLines="Horizontal" EmptyDataText="None.">
                    <Columns>
                        <asp:BoundField DataField="aident_number" HeaderText="Aident" />
                        <asp:BoundField DataField="employee_name" HeaderText="Employee" />
                        <asp:BoundField DataField="reg_multiplier" HeaderText="Regular" DataFormatString="{0:0.0000}" />
                        <asp:BoundField DataField="ot_multiplier" HeaderText="Overtime" DataFormatString="{0:0.0000}" />
                        <asp:BoundField DataField="effective_dt" HeaderText="Effective" DataFormatString="{0:MM/dd/yyyy}" />
                        <asp:ButtonField CommandName="VoidOverride" Text="Remove" ButtonType="Link" />
                    </Columns>
                </asp:GridView>
                <table>
                    <tr><td class="cs-label">Add: Aident number</td>
                        <td><asp:TextBox ID="txtOvAident" runat="server" Width="80px" MaxLength="12"></asp:TextBox>
                            Regular <asp:TextBox ID="txtOvReg" runat="server" Width="60px" MaxLength="8"></asp:TextBox>
                            Overtime <asp:TextBox ID="txtOvOt" runat="server" Width="60px" MaxLength="8"></asp:TextBox>
                            Effective <asp:TextBox ID="txtOvEffective" runat="server" Width="90px" MaxLength="10"></asp:TextBox>
                            <asp:Button ID="btnAddOverride" runat="server" Text="Add" OnClick="btnAddOverride_Click" /></td></tr>
                </table>
            </div>

            <div class="cs-box">
                <h3>Logins with access to this client</h3>
                <span class="cs-note">A time clock is a login with the TimeClock role. Removing access is not done here yet.</span>
                <asp:GridView ID="gvUsers" runat="server" AutoGenerateColumns="false" CellPadding="4" GridLines="Horizontal" EmptyDataText="No logins yet.">
                    <Columns>
                        <asp:BoundField DataField="UserName" HeaderText="Login" />
                        <asp:BoundField DataField="Roles" HeaderText="Roles" />
                        <asp:CheckBoxField DataField="preferred_client" HeaderText="Default client" />
                    </Columns>
                </asp:GridView>
                <table>
                    <tr><td class="cs-label">Give an existing login access:</td>
                        <td><asp:TextBox ID="txtExistingUser" runat="server" Width="160px" MaxLength="256"></asp:TextBox>
                            <asp:Button ID="btnGrantUser" runat="server" Text="Grant access" OnClick="btnGrantUser_Click" /></td></tr>
                    <tr><td class="cs-label">Create a new login:</td>
                        <td>Name <asp:TextBox ID="txtNewUser" runat="server" Width="130px" MaxLength="256"></asp:TextBox>
                            Password <asp:TextBox ID="txtNewPassword" runat="server" Width="110px" MaxLength="64"></asp:TextBox>
                            Role <asp:DropDownList ID="ddlNewUserRole" runat="server"></asp:DropDownList>
                            <asp:Button ID="btnCreateUser" runat="server" Text="Create login" OnClick="btnCreateUser_Click" />
                            <span class="cs-note"><br />The new login gets this client as its default. The password is shown as typed so you can read it back.</span></td></tr>
                </table>
            </div>

            <div class="cs-box">
                <h3>Departments and shifts</h3>
                <span class="cs-note">Each line is one shift tied to a department at the primary location. Times are 24-hour, HH:MM.</span>
                <asp:GridView ID="gvShifts" runat="server" AutoGenerateColumns="false" DataKeyNames="shift_id" OnRowCommand="gvShifts_RowCommand" CellPadding="4" GridLines="Horizontal" EmptyDataText="No shifts yet.">
                    <Columns>
                        <asp:BoundField DataField="department_name" HeaderText="Department" />
                        <asp:BoundField DataField="department_id" HeaderText="Dept ID" />
                        <asp:BoundField DataField="shift_desc" HeaderText="Shift" />
                        <asp:BoundField DataField="shift_id" HeaderText="Shift ID" />
                        <asp:BoundField DataField="shift_type" HeaderText="No." />
                        <asp:BoundField DataField="shift_start_time" HeaderText="Start" />
                        <asp:BoundField DataField="shift_end_time" HeaderText="End" />
                        <asp:BoundField DataField="shift_break_hours" HeaderText="Break" DataFormatString="{0:0.00}" />
                        <asp:BoundField DataField="tracking_start_time" HeaderText="Track from" />
                        <asp:BoundField DataField="tracking_end_time" HeaderText="Track to" />
                        <asp:CheckBoxField DataField="tracking_multi_day" HeaderText="Overnight" />
                        <asp:CheckBoxField DataField="is_void" HeaderText="Void" />
                        <asp:ButtonField CommandName="EditShift" Text="Change" ButtonType="Link" />
                    </Columns>
                </asp:GridView>
                <br /><b><asp:Label ID="lblShiftFormTitle" runat="server" Text="Add a shift"></asp:Label></b>
                <table>
                    <tr><td class="cs-label">Department:</td>
                        <td><asp:DropDownList ID="ddlShiftDept" runat="server"></asp:DropDownList>
                            &nbsp;or new: <asp:TextBox ID="txtNewDept" runat="server" Width="200px" MaxLength="200"></asp:TextBox>
                            <span class="cs-note"><br />Pick an existing department to add another shift to it, or leave it on "new" and type a name, e.g. 500 Production.</span></td></tr>
                    <tr><td class="cs-label">Shift description:</td>
                        <td><asp:TextBox ID="txtShiftDesc" runat="server" Width="260px" MaxLength="100"></asp:TextBox>
                            <span class="cs-note">e.g. 1st Shift - Production</span></td></tr>
                    <tr><td class="cs-label">Shift number:</td>
                        <td><asp:DropDownList ID="ddlShiftType" runat="server"></asp:DropDownList></td></tr>
                    <tr><td class="cs-label">Start / End:</td>
                        <td><asp:TextBox ID="txtShiftStart" runat="server" Width="50px" MaxLength="5"></asp:TextBox>
                            to <asp:TextBox ID="txtShiftEnd" runat="server" Width="50px" MaxLength="5"></asp:TextBox>
                            &nbsp;Break (hours) <asp:TextBox ID="txtShiftBreak" runat="server" Width="50px" MaxLength="5"></asp:TextBox>
                            <span class="cs-note">0.08 = 5 minutes, 0.50 = 30 minutes</span></td></tr>
                    <tr><td class="cs-label">Accept punches from / to:</td>
                        <td><asp:TextBox ID="txtTrackStart" runat="server" Width="50px" MaxLength="5"></asp:TextBox>
                            to <asp:TextBox ID="txtTrackEnd" runat="server" Width="50px" MaxLength="5"></asp:TextBox>
                            <span class="cs-note">The tracking window, e.g. 06:40 to 19:00 for a 06:55 to 15:00 shift. Overnight is worked out for you.</span></td></tr>
                    <tr id="rowShiftVoid" runat="server" visible="false"><td class="cs-label">Void this shift:</td>
                        <td><asp:CheckBox ID="chkShiftVoid" runat="server" />
                            <span class="cs-note">Switches the shift off without deleting it. Meant for one added by mistake; check rosters first.</span></td></tr>
                    <tr><td></td><td><asp:Button ID="btnAddShift" runat="server" Text="Add shift" OnClick="btnAddShift_Click" />
                            <asp:Button ID="btnCancelShiftEdit" runat="server" Text="Cancel" Visible="false" OnClick="btnCancelShiftEdit_Click" /></td></tr>
                </table>
            </div>

            <div class="cs-box">
                <h3>Starting pay rate and job code</h3>
                <span class="cs-note">The default for each shift, used for anyone without their own rate. "In effect today" means a row whose dates include today.</span>
                <asp:GridView ID="gvPay" runat="server" AutoGenerateColumns="false" CellPadding="4" GridLines="Horizontal" EmptyDataText="Add a shift first.">
                    <Columns>
                        <asp:BoundField DataField="department_name" HeaderText="Department" />
                        <asp:BoundField DataField="shift_desc" HeaderText="Shift" />
                        <asp:BoundField DataField="shift_id" HeaderText="Shift ID" />
                        <asp:BoundField DataField="pay_status" HeaderText="Default pay rate" />
                        <asp:BoundField DataField="job_status" HeaderText="Job code" />
                    </Columns>
                </asp:GridView>
                <table>
                    <tr><td class="cs-label">Set for shift:</td>
                        <td><asp:DropDownList ID="ddlPayShift" runat="server"></asp:DropDownList></td></tr>
                    <tr><td class="cs-label">Pay rate:</td>
                        <td>$ <asp:TextBox ID="txtPayRate" runat="server" Width="60px" MaxLength="8"></asp:TextBox>
                            <span class="cs-note">Leave blank to set only the job code.</span></td></tr>
                    <tr><td class="cs-label">Job code:</td>
                        <td><asp:TextBox ID="txtJobCode" runat="server" Width="260px" MaxLength="100"></asp:TextBox>
                            <span class="cs-note">Optional, e.g. 502 Manufacturing Operator</span></td></tr>
                    <tr><td class="cs-label">Effective from:</td>
                        <td><asp:TextBox ID="txtPayEffective" runat="server" Width="90px" MaxLength="10"></asp:TextBox>
                            <span class="cs-note">mm/dd/yyyy. Use a date on or before the first day anyone works.</span></td></tr>
                    <tr><td></td><td><asp:Button ID="btnSetPay" runat="server" Text="Set starting values" OnClick="btnSetPay_Click" />
                            <span class="cs-note"><br />Only for a shift that has none yet. To change a rate later, use Maintain Pay Rates, which closes the old rate at the right week.</span></td></tr>
                </table>
            </div>

            <div class="cs-box">
                <h3>Still to set up elsewhere</h3>
                <span class="cs-note">This page cannot change an existing pay rate or job code, set rates for individual employees, edit extra locations, or remove a login's access.
                Rosters and preferences have their own pages.</span>
            </div>
        </asp:Panel>
    </form>
</div>
</body>
</html>
