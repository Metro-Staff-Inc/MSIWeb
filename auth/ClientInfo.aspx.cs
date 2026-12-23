using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Web.Security;
using System.Web.UI.WebControls;
using MSI.Web.MSINet.DataAccess;

namespace MSI.Web.MSINet
{
    /// <summary>
    /// Create/Modify Clients. Stage 1: the client record and its primary location.
    /// Stage 2: billing multiplier, per-employee multipliers, and logins with access.
    /// Stage 3: departments and shifts (add only).
    /// Stage 4: starting default pay rate and job code per shift (first row only).
    /// Stage 5: change or void an existing shift.
    /// All writes go through the msinet_ClientSetup_* procedures (ClientSetupProcs.sql).
    /// Restricted to the itdept login.
    /// </summary>
    public partial class ClientInfo : BaseMSINetPage
    {
        protected static readonly log4net.ILog log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

        private const string NewClientValue = "0";
        private ClientSetupDB _db = new ClientSetupDB();

        protected void Page_Load(object sender, EventArgs e)
        {
            this.ctlSubHeader.SectionHeader = _clientInfo.ToString();
            this.ctlSubHeader.ClientInfo = _clientInfo;
            this.ctlSubHeader.Clients = _clients;

            if (!IsPostBack)
            {
                LoadClientLists(NewClientValue);
                ShowSelectedClient();
            }
        }

        protected override bool IsAuthorizedAccess()
        {
            if (Context.User.Identity.Name.ToLower().Equals("itdept"))
                base._isAuthorized = true;
            else
                base._isAuthorized = false;
            return base.IsAuthorizedAccess();
        }

        // ------------------------------------------------------------------ events

        protected void ddlClient_SelectedIndexChanged(object sender, EventArgs e)
        {
            EditingShiftId = 0;
            ShowSelectedClient();
        }

        protected void btnCreate_Click(object sender, EventArgs e)
        {
            int newId;
            if (!int.TryParse(txtNewId.Text.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out newId) || newId <= 0)
            {
                ShowMessage("The client ID must be a whole number greater than zero.", false);
                return;
            }

            int templateId;
            if (!int.TryParse(ddlTemplate.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out templateId))
            {
                ShowMessage("Pick a client to copy settings from.", false);
                return;
            }

            string name = txtNewName.Text.Trim();
            string prefix = txtNewPrefix.Text.Trim();

            int result;
            try
            {
                result = _db.CreateClient(newId, name, prefix, templateId, Context.User.Identity.Name);
            }
            catch (Exception ex)
            {
                log.Error("ClientInfo: create client failed", ex);
                ShowMessage("The client was not created. Database error: " + ex.Message, false);
                return;
            }

            if (result != 0)
            {
                ShowMessage("The client was not created. " + DescribeResult(result), false);
                return;
            }

            log.Info("ClientInfo: " + Context.User.Identity.Name + " created client " + newId.ToString(CultureInfo.InvariantCulture) + " " + name);
            LoadClientLists(newId.ToString(CultureInfo.InvariantCulture));
            ShowSelectedClient();
            ShowMessage("Client " + newId.ToString(CultureInfo.InvariantCulture) + " created. Now enter its location below. "
                + "It will appear in your client list the next time you log in.", true);
        }

        protected void btnSaveClient_Click(object sender, EventArgs e)
        {
            int clientId;
            if (!TryGetSelectedClientId(out clientId))
            {
                return;
            }

            int result;
            try
            {
                result = _db.UpdateClient(clientId, txtName.Text.Trim(), txtPrefix.Text.Trim(), chkActive.Checked);
            }
            catch (Exception ex)
            {
                log.Error("ClientInfo: update client failed", ex);
                ShowMessage("Nothing was saved. Database error: " + ex.Message, false);
                return;
            }

            if (result != 0)
            {
                ShowMessage("Nothing was saved. " + DescribeResult(result), false);
                return;
            }

            log.Info("ClientInfo: " + Context.User.Identity.Name + " updated client " + clientId.ToString(CultureInfo.InvariantCulture));
            LoadClientLists(clientId.ToString(CultureInfo.InvariantCulture));
            ShowSelectedClient();
            ShowMessage("Client details saved.", true);
        }

        protected void btnSaveLocation_Click(object sender, EventArgs e)
        {
            int clientId;
            if (!TryGetSelectedClientId(out clientId))
            {
                return;
            }

            string[] location = new string[]
            {
                txtLocName.Text.Trim(), txtLocAddr1.Text.Trim(), txtLocAddr2.Text.Trim(), txtLocCity.Text.Trim(),
                txtLocState.Text.Trim(), txtLocZip.Text.Trim(), txtLocZip4.Text.Trim(),
                txtLocPhoneArea.Text.Trim(), txtLocPhonePrefix.Text.Trim(), txtLocPhoneLast4.Text.Trim()
            };

            int result;
            try
            {
                // House convention: a client's primary location has the same number as the client.
                result = _db.SaveLocation(clientId, clientId, location);
            }
            catch (Exception ex)
            {
                log.Error("ClientInfo: save location failed", ex);
                ShowMessage("The location was not saved. Database error: " + ex.Message, false);
                return;
            }

            if (result != 0)
            {
                ShowMessage("The location was not saved. " + DescribeLocationResult(result), false);
                return;
            }

            log.Info("ClientInfo: " + Context.User.Identity.Name + " saved location for client " + clientId.ToString(CultureInfo.InvariantCulture));
            ShowSelectedClient();
            ShowMessage("Location saved.", true);
        }

        // ------------------------------------------------------------------ stage 2 events

        protected void btnSaveMultiplier_Click(object sender, EventArgs e)
        {
            int clientId;
            if (!TryGetSelectedClientId(out clientId))
            {
                return;
            }

            decimal multiplier;
            decimal otMultiplier;
            if (!TryParseMultiplier(txtMultiplier.Text, out multiplier) || !TryParseMultiplier(txtOtMultiplier.Text, out otMultiplier))
            {
                ShowMessage("Multipliers must be numbers greater than zero, for example 1.28.", false);
                return;
            }

            DateTime effective = DateTime.Today;
            if (rowMultiplierEffective.Visible && !TryParseDate(txtMultiplierEffective.Text, out effective))
            {
                ShowMessage("Enter the effective date as mm/dd/yyyy.", false);
                return;
            }

            int result;
            try
            {
                result = _db.SaveMultiplier(clientId, multiplier, otMultiplier, effective);
            }
            catch (Exception ex)
            {
                log.Error("ClientInfo: save multiplier failed", ex);
                ShowMessage("The multiplier was not saved. Database error: " + ex.Message, false);
                return;
            }

            if (result != 0)
            {
                ShowMessage("The multiplier was not saved. " + (result == 2 ? "Multipliers must be greater than zero." : "Result code " + result.ToString(CultureInfo.InvariantCulture) + "."), false);
                return;
            }

            log.Info("ClientInfo: " + Context.User.Identity.Name + " set multiplier for client " + clientId.ToString(CultureInfo.InvariantCulture)
                + " to " + multiplier.ToString(CultureInfo.InvariantCulture) + " / " + otMultiplier.ToString(CultureInfo.InvariantCulture));
            ShowSelectedClient();
            ShowMessage("Multiplier saved. Reports pick it up the next time each user logs in.", true);
        }

        protected void btnAddOverride_Click(object sender, EventArgs e)
        {
            int clientId;
            if (!TryGetSelectedClientId(out clientId))
            {
                return;
            }

            decimal reg;
            decimal ot;
            if (!TryParseMultiplier(txtOvReg.Text, out reg) || !TryParseMultiplier(txtOvOt.Text, out ot))
            {
                ShowMessage("Both multipliers for the employee must be numbers greater than zero.", false);
                return;
            }

            DateTime effective;
            if (!TryParseDate(txtOvEffective.Text, out effective))
            {
                ShowMessage("Enter the effective date as mm/dd/yyyy.", false);
                return;
            }

            int result;
            try
            {
                result = _db.AddMultiplierOverride(clientId, txtOvAident.Text.Trim(), reg, ot, effective);
            }
            catch (Exception ex)
            {
                log.Error("ClientInfo: add multiplier override failed", ex);
                ShowMessage("Nothing was added. Database error: " + ex.Message, false);
                return;
            }

            if (result != 0)
            {
                ShowMessage("Nothing was added. " + (result == 2 ? "No employee has that Aident number." : "Result code " + result.ToString(CultureInfo.InvariantCulture) + "."), false);
                return;
            }

            log.Info("ClientInfo: " + Context.User.Identity.Name + " added multiplier override for " + txtOvAident.Text.Trim()
                + " at client " + clientId.ToString(CultureInfo.InvariantCulture));
            txtOvAident.Text = string.Empty;
            txtOvReg.Text = string.Empty;
            txtOvOt.Text = string.Empty;
            ShowSelectedClient();
            ShowMessage("Employee multiplier added.", true);
        }

        protected void gvOverrides_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "VoidOverride")
            {
                return;
            }

            int clientId;
            if (!TryGetSelectedClientId(out clientId))
            {
                return;
            }

            int rowIndex;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out rowIndex) || rowIndex < 0 || rowIndex >= gvOverrides.DataKeys.Count)
            {
                return;
            }
            int overrideId = Convert.ToInt32(gvOverrides.DataKeys[rowIndex].Value);

            try
            {
                int result = _db.VoidMultiplierOverride(clientId, overrideId);
                if (result != 0)
                {
                    ShowMessage("That row was not found; nothing changed.", false);
                    return;
                }
            }
            catch (Exception ex)
            {
                log.Error("ClientInfo: void multiplier override failed", ex);
                ShowMessage("Nothing changed. Database error: " + ex.Message, false);
                return;
            }

            log.Info("ClientInfo: " + Context.User.Identity.Name + " voided multiplier override " + overrideId.ToString(CultureInfo.InvariantCulture));
            ShowSelectedClient();
            ShowMessage("Employee multiplier removed (the row is kept, marked void).", true);
        }

        protected void btnGrantUser_Click(object sender, EventArgs e)
        {
            int clientId;
            if (!TryGetSelectedClientId(out clientId))
            {
                return;
            }

            string userName = txtExistingUser.Text.Trim();
            if (userName.Length == 0 || Membership.GetUser(userName) == null)
            {
                ShowMessage("There is no login named '" + userName + "'.", false);
                return;
            }

            if (_db.UserHasClient(userName, clientId))
            {
                ShowMessage("That login already has access to this client.", false);
                return;
            }

            try
            {
                new UserManagementDB().AddUserToClient(userName, clientId, false, false);
            }
            catch (Exception ex)
            {
                log.Error("ClientInfo: grant access failed", ex);
                ShowMessage("Access was not granted. Database error: " + ex.Message, false);
                return;
            }

            log.Info("ClientInfo: " + Context.User.Identity.Name + " gave " + userName + " access to client " + clientId.ToString(CultureInfo.InvariantCulture));
            txtExistingUser.Text = string.Empty;
            ShowSelectedClient();
            ShowMessage(userName + " now has access. They will see the client the next time they log in.", true);
        }

        protected void btnCreateUser_Click(object sender, EventArgs e)
        {
            int clientId;
            if (!TryGetSelectedClientId(out clientId))
            {
                return;
            }

            string userName = txtNewUser.Text.Trim();
            string password = txtNewPassword.Text;
            string role = ddlNewUserRole.SelectedValue;
            if (userName.Length == 0 || password.Length == 0)
            {
                ShowMessage("Enter both a login name and a password.", false);
                return;
            }

            // Step 1: the login itself.
            MembershipCreateStatus status;
            try
            {
                // Same placeholder email the User Viewer gives new logins; a login with no email breaks its user list.
                Membership.CreateUser(userName, password, userName + "@noemail.local", null, null, true, out status);
            }
            catch (Exception ex)
            {
                log.Error("ClientInfo: create login failed", ex);
                ShowMessage("The login was not created: " + ex.Message, false);
                return;
            }
            if (status != MembershipCreateStatus.Success)
            {
                ShowMessage("The login was not created: " + DescribeCreateStatus(status), false);
                return;
            }

            // Steps 2 and 3 are separate saves. If one fails the login still exists, so say exactly what is missing.
            string problems = string.Empty;
            try
            {
                new UserManagementDB().AddUserToClient(userName, clientId, true, false);
            }
            catch (Exception ex)
            {
                log.Error("ClientInfo: new login created but client access failed", ex);
                problems += " It was NOT given access to this client (" + ex.Message + "); use 'Grant access' above.";
            }

            if (role.Length > 0)
            {
                try
                {
                    Roles.AddUserToRole(userName, role);
                }
                catch (Exception ex)
                {
                    log.Error("ClientInfo: new login created but role failed", ex);
                    problems += " It was NOT added to the " + role + " role (" + ex.Message + "); add it on Set User Roles.";
                }
            }

            log.Info("ClientInfo: " + Context.User.Identity.Name + " created login " + userName + " for client " + clientId.ToString(CultureInfo.InvariantCulture)
                + (role.Length > 0 ? " with role " + role : string.Empty));
            txtNewUser.Text = string.Empty;
            txtNewPassword.Text = string.Empty;
            ShowSelectedClient();
            ShowMessage("Login " + userName + " created." + problems, problems.Length == 0);
        }

        // ------------------------------------------------------------------ stage 3 events

        /// <summary>The shift being changed, or 0 when the form is in "add" mode.</summary>
        private int EditingShiftId
        {
            get { return ViewState["EditingShiftId"] == null ? 0 : (int)ViewState["EditingShiftId"]; }
            set { ViewState["EditingShiftId"] = value; }
        }

        protected void gvShifts_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName != "EditShift")
            {
                return;
            }

            int clientId;
            if (!TryGetSelectedClientId(out clientId))
            {
                return;
            }

            int rowIndex;
            if (!int.TryParse(Convert.ToString(e.CommandArgument), out rowIndex) || rowIndex < 0 || rowIndex >= gvShifts.DataKeys.Count)
            {
                return;
            }
            int shiftId = Convert.ToInt32(gvShifts.DataKeys[rowIndex].Value);

            DataRow[] found = _db.GetShifts(clientId).Select("shift_id = " + shiftId.ToString(CultureInfo.InvariantCulture));
            if (found.Length == 0)
            {
                ShowMessage("That shift was not found.", false);
                return;
            }

            DataRow shift = found[0];
            EditingShiftId = shiftId;
            txtNewDept.Text = string.Empty;
            txtShiftDesc.Text = Convert.ToString(shift["shift_desc"]);
            txtShiftStart.Text = Convert.ToString(shift["shift_start_time"]).Trim();
            txtShiftEnd.Text = Convert.ToString(shift["shift_end_time"]).Trim();
            txtShiftBreak.Text = Convert.ToDecimal(shift["shift_break_hours"]).ToString("0.00", CultureInfo.InvariantCulture);
            txtTrackStart.Text = Convert.ToString(shift["tracking_start_time"]).Trim();
            txtTrackEnd.Text = Convert.ToString(shift["tracking_end_time"]).Trim();
            chkShiftVoid.Checked = Convert.ToBoolean(shift["is_void"]);

            ShowSelectedClient();

            // Show which department and shift number it has; neither can be changed here.
            string departmentId = shift["department_id"] == DBNull.Value ? "0" : Convert.ToInt32(shift["department_id"]).ToString(CultureInfo.InvariantCulture);
            if (ddlShiftDept.Items.FindByValue(departmentId) != null)
            {
                ddlShiftDept.SelectedValue = departmentId;
            }
            string shiftType = shift["shift_type"] == DBNull.Value ? string.Empty : Convert.ToInt32(shift["shift_type"]).ToString(CultureInfo.InvariantCulture);
            if (ddlShiftType.Items.FindByValue(shiftType) != null)
            {
                ddlShiftType.SelectedValue = shiftType;
            }
        }

        protected void btnCancelShiftEdit_Click(object sender, EventArgs e)
        {
            EditingShiftId = 0;
            txtShiftDesc.Text = string.Empty;
            ShowSelectedClient();
        }

        private void SaveShiftChanges(int clientId)
        {
            string start;
            string end;
            string trackStart;
            string trackEnd;
            if (!TryNormalizeTime(txtShiftStart.Text, out start) || !TryNormalizeTime(txtShiftEnd.Text, out end)
                || !TryNormalizeTime(txtTrackStart.Text, out trackStart) || !TryNormalizeTime(txtTrackEnd.Text, out trackEnd))
            {
                ShowMessage("Enter all four times as 24-hour HH:MM, for example 06:55 or 23:00.", false);
                return;
            }

            decimal breakHours;
            if (!decimal.TryParse(txtShiftBreak.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out breakHours)
                || breakHours < 0M || breakHours > 9.99M)
            {
                ShowMessage("Enter the break in hours, for example 0.08 or 0.50. Use 0 for none.", false);
                return;
            }

            bool multiDay = string.CompareOrdinal(trackEnd, trackStart) <= 0;
            int shiftId = EditingShiftId;

            int result;
            try
            {
                result = _db.UpdateShift(clientId, shiftId, txtShiftDesc.Text.Trim(), start, end, breakHours, trackStart, trackEnd, multiDay, chkShiftVoid.Checked);
            }
            catch (Exception ex)
            {
                log.Error("ClientInfo: update shift failed", ex);
                ShowMessage("The shift may be only partly changed. Database error: " + ex.Message + " Check the list above.", false);
                return;
            }

            if (result != 0)
            {
                ShowMessage("The shift was not changed. " + DescribeShiftResult(result), false);
                return;
            }

            log.Info("ClientInfo: " + Context.User.Identity.Name + " changed shift " + shiftId.ToString(CultureInfo.InvariantCulture)
                + " at client " + clientId.ToString(CultureInfo.InvariantCulture) + (chkShiftVoid.Checked ? " (void)" : string.Empty));
            EditingShiftId = 0;
            txtShiftDesc.Text = string.Empty;
            ShowSelectedClient();
            ShowMessage("Shift " + shiftId.ToString(CultureInfo.InvariantCulture) + " saved. "
                + "People already rostered keep the break on their own roster.", true);
        }

        protected void btnAddShift_Click(object sender, EventArgs e)
        {
            int clientId;
            if (!TryGetSelectedClientId(out clientId))
            {
                return;
            }

            if (EditingShiftId != 0)
            {
                SaveShiftChanges(clientId);
                return;
            }

            int departmentId;
            if (!int.TryParse(ddlShiftDept.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out departmentId))
            {
                departmentId = 0;
            }
            string newDepartment = txtNewDept.Text.Trim();
            if (departmentId != 0 && newDepartment.Length > 0)
            {
                ShowMessage("Either pick an existing department or type a new name, not both.", false);
                return;
            }

            int shiftType;
            if (!int.TryParse(ddlShiftType.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out shiftType))
            {
                ShowMessage("Pick a shift number.", false);
                return;
            }

            string start;
            string end;
            string trackStart;
            string trackEnd;
            if (!TryNormalizeTime(txtShiftStart.Text, out start) || !TryNormalizeTime(txtShiftEnd.Text, out end)
                || !TryNormalizeTime(txtTrackStart.Text, out trackStart) || !TryNormalizeTime(txtTrackEnd.Text, out trackEnd))
            {
                ShowMessage("Enter all four times as 24-hour HH:MM, for example 06:55 or 23:00.", false);
                return;
            }

            decimal breakHours;
            if (!decimal.TryParse(txtShiftBreak.Text.Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out breakHours)
                || breakHours < 0M || breakHours > 9.99M)
            {
                ShowMessage("Enter the break in hours, for example 0.08 or 0.50. Use 0 for none.", false);
                return;
            }

            // A tracking window that ends at or before it starts runs past midnight (Thermoflex 3rd shift: 22:40 to 11:00).
            bool multiDay = string.CompareOrdinal(trackEnd, trackStart) <= 0;

            int[] newIds;
            int result;
            try
            {
                // House convention: the primary location has the same number as the client.
                result = _db.AddShift(clientId, clientId, departmentId, newDepartment, txtShiftDesc.Text.Trim(), shiftType,
                    start, end, breakHours, trackStart, trackEnd, multiDay, out newIds);
            }
            catch (Exception ex)
            {
                log.Error("ClientInfo: add shift failed", ex);
                ShowSelectedClient();
                ShowMessage("The shift may be only partly added. Database error: " + ex.Message
                    + " Check the list above: if the shift is not in it, nothing usable was created and you can add it again.", false);
                return;
            }

            if (result != 0)
            {
                ShowMessage("The shift was not added. " + DescribeShiftResult(result), false);
                return;
            }

            log.Info("ClientInfo: " + Context.User.Identity.Name + " added shift " + newIds[1].ToString(CultureInfo.InvariantCulture)
                + " (department " + newIds[0].ToString(CultureInfo.InvariantCulture) + ") to client " + clientId.ToString(CultureInfo.InvariantCulture));
            txtNewDept.Text = string.Empty;
            txtShiftDesc.Text = string.Empty;
            ShowSelectedClient();
            if (ddlShiftDept.Items.FindByValue(newIds[0].ToString(CultureInfo.InvariantCulture)) != null)
            {
                ddlShiftDept.SelectedValue = newIds[0].ToString(CultureInfo.InvariantCulture);   // ready for the next shift of the same department
            }
            ShowMessage("Shift added: department " + newIds[0].ToString(CultureInfo.InvariantCulture)
                + ", shift " + newIds[1].ToString(CultureInfo.InvariantCulture) + ".", true);
        }

        // ------------------------------------------------------------------ stage 4 events

        protected void btnSetPay_Click(object sender, EventArgs e)
        {
            int clientId;
            if (!TryGetSelectedClientId(out clientId))
            {
                return;
            }

            int shiftId;
            if (!int.TryParse(ddlPayShift.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out shiftId) || shiftId <= 0)
            {
                ShowMessage("Pick a shift.", false);
                return;
            }

            string payText = txtPayRate.Text.Trim().TrimStart('$');
            string jobCode = txtJobCode.Text.Trim();
            if (payText.Length == 0 && jobCode.Length == 0)
            {
                ShowMessage("Enter a pay rate, a job code, or both.", false);
                return;
            }

            decimal payRate = 0M;
            if (payText.Length > 0 && (!decimal.TryParse(payText, NumberStyles.Number, CultureInfo.InvariantCulture, out payRate) || payRate <= 0M || payRate > 500M))
            {
                ShowMessage("The pay rate must be a dollar amount such as 16.22.", false);
                return;
            }

            DateTime effective;
            if (!TryParseDate(txtPayEffective.Text, out effective))
            {
                ShowMessage("Enter the effective date as mm/dd/yyyy.", false);
                return;
            }

            // Two independent saves. Report each one separately so a partial result is clear.
            string done = string.Empty;
            string notDone = string.Empty;
            string user = Context.User.Identity.Name;

            if (payText.Length > 0)
            {
                try
                {
                    int result = _db.AddInitialPayRate(clientId, shiftId, payRate, effective, user);
                    if (result == 0) done += " Pay rate set.";
                    else if (result == 3) notDone += " Pay rate NOT set: this shift already has one. Change it on Maintain Pay Rates.";
                    else notDone += " Pay rate NOT set (result code " + result.ToString(CultureInfo.InvariantCulture) + ").";
                }
                catch (Exception ex)
                {
                    log.Error("ClientInfo: add initial pay rate failed", ex);
                    notDone += " Pay rate NOT set. Database error: " + ex.Message;
                }
            }

            if (jobCode.Length > 0)
            {
                try
                {
                    int result = _db.AddInitialJobCode(clientId, shiftId, jobCode, effective, user);
                    if (result == 0) done += " Job code set.";
                    else if (result == 3) notDone += " Job code NOT set: this shift already has one.";
                    else notDone += " Job code NOT set (result code " + result.ToString(CultureInfo.InvariantCulture) + ").";
                }
                catch (Exception ex)
                {
                    log.Error("ClientInfo: add initial job code failed", ex);
                    notDone += " Job code NOT set. Database error: " + ex.Message;
                }
            }

            log.Info("ClientInfo: " + user + " set starting pay/job code for shift " + shiftId.ToString(CultureInfo.InvariantCulture)
                + " at client " + clientId.ToString(CultureInfo.InvariantCulture) + ":" + done + notDone);
            if (notDone.Length == 0)
            {
                txtPayRate.Text = string.Empty;
            }
            ShowSelectedClient();
            ShowMessage((done + notDone).Trim(), notDone.Length == 0);
        }

        // ------------------------------------------------------------------ helpers

        private void LoadClientLists(string selectedValue)
        {
            List<object[]> clients = _db.GetAllClients();

            ddlClient.Items.Clear();
            ddlClient.Items.Add(new ListItem("-- Add a new client --", NewClientValue));
            ddlTemplate.Items.Clear();

            foreach (object[] client in clients)
            {
                string id = ((int)client[0]).ToString(CultureInfo.InvariantCulture);
                string text = (string)client[1] + " (" + id + ")" + ((bool)client[2] ? string.Empty : " - inactive");
                ddlClient.Items.Add(new ListItem(text, id));
                ddlTemplate.Items.Add(new ListItem(text, id));
            }

            if (ddlClient.Items.FindByValue(selectedValue) != null)
            {
                ddlClient.SelectedValue = selectedValue;
            }

            // Default the template to the client the user is currently working in, when it is in the list.
            string current = _clientInfo.ClientID.ToString(CultureInfo.InvariantCulture);
            if (ddlTemplate.Items.FindByValue(current) != null)
            {
                ddlTemplate.SelectedValue = current;
            }
        }

        private void ShowSelectedClient()
        {
            if (ddlClient.SelectedValue == NewClientValue)
            {
                pnlNew.Visible = true;
                pnlEdit.Visible = false;
                txtNewId.Text = _db.SuggestNextClientId().ToString(CultureInfo.InvariantCulture);
                txtNewName.Text = string.Empty;
                return;
            }

            int clientId;
            if (!TryGetSelectedClientId(out clientId))
            {
                return;
            }

            object[] client = _db.GetClient(clientId);
            if (client == null)
            {
                pnlNew.Visible = false;
                pnlEdit.Visible = false;
                ShowMessage("That client no longer exists.", false);
                return;
            }

            pnlNew.Visible = false;
            pnlEdit.Visible = true;
            lblClientId.Text = clientId.ToString(CultureInfo.InvariantCulture);
            txtName.Text = (string)client[0];
            txtPrefix.Text = (string)client[1];
            chkActive.Checked = (bool)client[2];

            string[] location = _db.GetLocation(clientId, clientId);
            int others = _db.CountOtherLocations(clientId, clientId);
            if (location == null)
            {
                location = new string[] { (string)client[0], "", "", "", "", "", "", "", "", "" };
                lblLocationStatus.Text = "This client has no primary location yet. Fill it in and save."
                    + (others > 0 ? " It does have " + others.ToString(CultureInfo.InvariantCulture) + " location(s) under other numbers, which this page does not edit." : string.Empty);
            }
            else
            {
                lblLocationStatus.Text = others > 0
                    ? "This client also has " + others.ToString(CultureInfo.InvariantCulture) + " other location(s), which this page does not edit yet."
                    : string.Empty;
            }

            txtLocName.Text = location[0];
            txtLocAddr1.Text = location[1];
            txtLocAddr2.Text = location[2];
            txtLocCity.Text = location[3];
            txtLocState.Text = location[4];
            txtLocZip.Text = location[5];
            txtLocZip4.Text = location[6];
            txtLocPhoneArea.Text = location[7];
            txtLocPhonePrefix.Text = location[8];
            txtLocPhoneLast4.Text = location[9];

            ShowMultipliersAndUsers(clientId);
            ShowShifts(clientId, _db.GetLocation(clientId, clientId) != null);
            ShowPayAndJobCodes(clientId);
        }

        private void ShowPayAndJobCodes(int clientId)
        {
            DataTable rows = _db.GetShiftPayAndJobCodes(clientId);
            rows.Columns.Add("pay_status", typeof(string));
            rows.Columns.Add("job_status", typeof(string));

            string previous = ddlPayShift.SelectedValue;
            ddlPayShift.Items.Clear();

            foreach (DataRow row in rows.Rows)
            {
                int payRows = Convert.ToInt32(row["pay_rows"]);
                int jobRows = Convert.ToInt32(row["job_rows"]);

                if (row["pay_now"] != DBNull.Value)
                {
                    row["pay_status"] = "$" + Convert.ToDecimal(row["pay_now"]).ToString("0.00", CultureInfo.InvariantCulture);
                }
                else if (payRows == 0)
                {
                    row["pay_status"] = "none yet";
                }
                else
                {
                    row["pay_status"] = "NO RATE IN EFFECT TODAY (" + payRows.ToString(CultureInfo.InvariantCulture) + " row(s) exist, none covers today)";
                }

                if (row["job_now"] != DBNull.Value)
                {
                    row["job_status"] = Convert.ToString(row["job_now"]);
                }
                else
                {
                    row["job_status"] = jobRows == 0 ? "none" : "none in effect today";
                }

                string id = Convert.ToInt32(row["shift_id"]).ToString(CultureInfo.InvariantCulture);
                ddlPayShift.Items.Add(new ListItem(Convert.ToString(row["shift_desc"]) + " (" + id + ")", id));
            }

            if (ddlPayShift.Items.FindByValue(previous) != null)
            {
                ddlPayShift.SelectedValue = previous;
            }

            gvPay.DataSource = rows;
            gvPay.DataBind();

            if (txtPayEffective.Text.Trim().Length == 0)
            {
                txtPayEffective.Text = DateTime.Today.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);
            }
            btnSetPay.Enabled = rows.Rows.Count > 0;
        }

        private void ShowShifts(int clientId, bool hasPrimaryLocation)
        {
            DataTable shifts = _db.GetShifts(clientId);
            gvShifts.DataSource = shifts;
            gvShifts.DataBind();

            // Departments this client already uses, for "add another shift to it".
            string previous = ddlShiftDept.SelectedValue;
            ddlShiftDept.Items.Clear();
            ddlShiftDept.Items.Add(new ListItem("(new department)", "0"));
            foreach (DataRow row in shifts.Rows)
            {
                if (row["department_id"] == DBNull.Value)
                {
                    continue;
                }
                string id = Convert.ToInt32(row["department_id"]).ToString(CultureInfo.InvariantCulture);
                if (ddlShiftDept.Items.FindByValue(id) == null)
                {
                    ddlShiftDept.Items.Add(new ListItem(Convert.ToString(row["department_name"]) + " (" + id + ")", id));
                }
            }
            if (ddlShiftDept.Items.FindByValue(previous) != null)
            {
                ddlShiftDept.SelectedValue = previous;
            }

            if (ddlShiftType.Items.Count == 0)
            {
                foreach (DataRow row in _db.GetShiftTypes().Rows)
                {
                    string type = Convert.ToInt32(row["shift_type"]).ToString(CultureInfo.InvariantCulture);
                    ddlShiftType.Items.Add(new ListItem(type + " - " + Convert.ToString(row["shift_name"]).Trim(), type));
                }
            }

            // A shift is tied to the primary location, so that has to exist first.
            bool editing = EditingShiftId != 0;
            btnAddShift.Enabled = hasPrimaryLocation || editing;
            btnAddShift.ToolTip = btnAddShift.Enabled ? string.Empty : "Save the primary location first.";

            // The same form adds a shift or changes one. When changing, the department and shift number are locked.
            lblShiftFormTitle.Text = editing ? "Change shift " + EditingShiftId.ToString(CultureInfo.InvariantCulture) : "Add a shift";
            btnAddShift.Text = editing ? "Save shift changes" : "Add shift";
            btnCancelShiftEdit.Visible = editing;
            rowShiftVoid.Visible = editing;
            ddlShiftDept.Enabled = !editing;
            txtNewDept.Enabled = !editing;
            ddlShiftType.Enabled = !editing;
            if (!editing)
            {
                chkShiftVoid.Checked = false;
            }
        }

        /// <summary>Accepts 6:55, 06:55 or 0655 and returns 06:55. Rejects anything that is not a real time of day.</summary>
        private static bool TryNormalizeTime(string text, out string normalized)
        {
            normalized = string.Empty;
            string value = (text ?? string.Empty).Trim();
            if (value.Length == 4 && value.IndexOf(':') < 0)
            {
                value = value.Substring(0, 2) + ":" + value.Substring(2);
            }

            string[] parts = value.Split(':');
            int hours;
            int minutes;
            if (parts.Length != 2
                || !int.TryParse(parts[0], NumberStyles.None, CultureInfo.InvariantCulture, out hours)
                || !int.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out minutes)
                || hours < 0 || hours > 23 || minutes < 0 || minutes > 59 || parts[1].Length != 2)
            {
                return false;
            }

            normalized = hours.ToString("00", CultureInfo.InvariantCulture) + ":" + minutes.ToString("00", CultureInfo.InvariantCulture);
            return true;
        }

        private static string DescribeShiftResult(int code)
        {
            switch (code)
            {
                case 1: return "The client was not found.";
                case 2: return "Save the primary location first.";
                case 3: return "Type a name for the new department, or pick an existing one.";
                case 4: return "That shift number is not one WebTrax knows.";
                case 5: return "That department is not one this client already uses.";
                case 6: return "A time is not in 24-hour HH:MM form.";
                case 7: return "Enter a shift description.";
                default: return "Unexpected result code " + code.ToString(CultureInfo.InvariantCulture) + ".";
            }
        }

        private void ShowMultipliersAndUsers(int clientId)
        {
            string today = DateTime.Today.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);

            object[] multiplier = _db.GetMultiplier(clientId);
            if (multiplier == null)
            {
                lblMultiplierStatus.Text = "No billing multiplier yet. Bill-rate reports will not run for this client until one is saved.";
                txtMultiplier.Text = string.Empty;
                txtOtMultiplier.Text = string.Empty;
                txtMultiplierEffective.Text = today;
                rowMultiplierEffective.Visible = true;
            }
            else
            {
                lblMultiplierStatus.Text = "In effect since " + ((DateTime)multiplier[2]).ToString("MM/dd/yyyy", CultureInfo.InvariantCulture) + ".";
                txtMultiplier.Text = ((decimal)multiplier[0]).ToString("0.0000", CultureInfo.InvariantCulture);
                txtOtMultiplier.Text = ((decimal)multiplier[1]).ToString("0.0000", CultureInfo.InvariantCulture);
                rowMultiplierEffective.Visible = false;
            }

            gvOverrides.DataSource = _db.GetMultiplierOverrides(clientId);
            gvOverrides.DataBind();
            if (txtOvEffective.Text.Trim().Length == 0)
            {
                txtOvEffective.Text = today;
            }

            DataTable users = _db.GetClientUsers(clientId);
            users.Columns.Add("Roles", typeof(string));
            foreach (DataRow row in users.Rows)
            {
                try
                {
                    row["Roles"] = string.Join(", ", Roles.GetRolesForUser(Convert.ToString(row["UserName"])));
                }
                catch (Exception)
                {
                    row["Roles"] = "(could not read roles)";
                }
            }
            gvUsers.DataSource = users;
            gvUsers.DataBind();

            if (ddlNewUserRole.Items.Count == 0)
            {
                ddlNewUserRole.Items.Add(new ListItem("(no role)", string.Empty));
                foreach (string roleName in Roles.GetAllRoles())
                {
                    ddlNewUserRole.Items.Add(new ListItem(roleName, roleName));
                }
            }
        }

        private static bool TryParseMultiplier(string text, out decimal value)
        {
            return decimal.TryParse((text ?? string.Empty).Trim(), NumberStyles.Number, CultureInfo.InvariantCulture, out value)
                && value > 0M && value < 100M;
        }

        private static bool TryParseDate(string text, out DateTime value)
        {
            return DateTime.TryParse((text ?? string.Empty).Trim(), CultureInfo.GetCultureInfo("en-US"), DateTimeStyles.None, out value)
                && value.Year >= 2000 && value.Year < 2100;
        }

        private static string DescribeCreateStatus(MembershipCreateStatus status)
        {
            switch (status)
            {
                case MembershipCreateStatus.DuplicateUserName: return "that login name is already taken.";
                case MembershipCreateStatus.InvalidPassword: return "the password does not meet the site's rules (at least 5 characters).";
                case MembershipCreateStatus.InvalidUserName: return "that login name is not allowed.";
                default: return status.ToString() + ".";
            }
        }

        private bool TryGetSelectedClientId(out int clientId)
        {
            if (!int.TryParse(ddlClient.SelectedValue, NumberStyles.Integer, CultureInfo.InvariantCulture, out clientId) || clientId <= 0)
            {
                ShowMessage("Pick a client first.", false);
                return false;
            }
            return true;
        }

        private void ShowMessage(string text, bool ok)
        {
            lblMessage.Text = Server.HtmlEncode(text);
            lblMessage.CssClass = ok ? "cs-msg-ok" : "cs-msg-err";
            pnlModal.Visible = true;   // shown once; it is not kept in view state, so the next postback starts with it hidden
        }

        private static string DescribeResult(int code)
        {
            switch (code)
            {
                case 1: return "Enter a client name.";
                case 2: return "The client chosen to copy settings from (or to update) was not found.";
                case 3: return "Another client already has that name.";
                case 4: return "That client ID is already in use. Pick a different number.";
                case 5: return "The badge prefix must be a single letter.";
                default: return "Unexpected result code " + code.ToString(CultureInfo.InvariantCulture) + ".";
            }
        }

        private static string DescribeLocationResult(int code)
        {
            switch (code)
            {
                case 1: return "Enter a location name.";
                case 2: return "The client was not found.";
                case 3: return "The state must be two letters.";
                default: return "Unexpected result code " + code.ToString(CultureInfo.InvariantCulture) + ".";
            }
        }
    }
}
