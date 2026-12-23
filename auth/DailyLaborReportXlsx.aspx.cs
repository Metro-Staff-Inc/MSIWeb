using System;
using System.Globalization;
using System.Text;
using System.Web;
using System.Web.UI;
using MSI.Web.MSINet.BusinessEntities;
using MSI.Web.MSINet.BusinessLogic;
// "HoursReport" alone would mean the page class in auth/HoursReport.aspx.cs (same namespace), so alias the entity.
using HoursReportData = MSI.Web.MSINet.BusinessEntities.HoursReport;

namespace MSI.Web.MSINet
{
    /// <summary>
    /// Downloads the Daily Labor Report workbook for the logged-in client.
    ///
    ///   date     week ending date (same value the other Hours Report exports receive)
    ///   through  optional; last day to include. Default is yesterday, capped at the week ending date.
    ///
    /// Only clients listed in appSettings DailyLaborReport.ClientIds can run it.
    /// </summary>
    public partial class DailyLaborReportXlsx : BaseMSINetPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack)
            {
                return;
            }

            if (!DailyLaborReportBL.IsEnabledForClient(_clientInfo.ClientID))
            {
                WriteMessage(403, "The Daily Labor Report is not turned on for this client.");
                return;
            }

            DateTime weekEnding;
            if (!TryGetDate("date", out weekEnding))
            {
                WriteMessage(400, "Missing or invalid date parameter.");
                return;
            }
            weekEnding = weekEnding.Date;
            DateTime weekStart = weekEnding.AddDays(-6);

            // Never include today: the day is not finished, so its hours are incomplete.
            DateTime through = DateTime.Today.AddDays(-1);
            if (through > weekEnding)
            {
                through = weekEnding;
            }

            DateTime requestedThrough;
            if (TryGetDate("through", out requestedThrough) && requestedThrough.Date < through)
            {
                through = requestedThrough.Date;
            }

            if (through < weekStart)
            {
                WriteMessage(200, "No finished days yet for the week of " + weekStart.ToString("M/d/yyyy", CultureInfo.InvariantCulture)
                    + ". Pick the previous week ending date on the Hours Report and export again.");
                return;
            }

            DailyLaborReportOptions options = new DailyLaborReportOptions();
            options.WeekStart = weekStart;
            options.ThroughDate = through;
            options.UseBillRate = DailyLaborReportBL.UseBillRate();
            options.RegularMultiplier = _clientInfo.Multiplier;
            options.OTMultiplier = _clientInfo.OTMultiplier > 0M ? _clientInfo.OTMultiplier : _clientInfo.Multiplier;

            if (options.UseBillRate && options.RegularMultiplier <= 0M)
            {
                // Refuse rather than send a customer a sheet full of $0.00 rates.
                WriteMessage(500, "The Daily Labor Report is set to show bill rates, but no billing multiplier is loaded for this client. "
                    + "Nothing was exported. Check the client's multiplier, or set DailyLaborReport.RateBasis to pay.");
                return;
            }

            if (options.UseBillRate)
            {
                // Per-employee multipliers agreed with the customer; they replace the client multiplier for those people.
                options.MultiplierOverrides = new MSI.Web.MSINet.DataAccess.DailyLaborReportDB()
                    .GetMultiplierOverrides(_clientInfo.ClientID, through.AddDays(1));
            }

            HoursReportData hoursReport = LoadHoursReport(weekEnding);

            // ?debug=1 returns a plain-text description of what the Hours Report handed back, instead of the workbook.
            if ("1".Equals(Request.QueryString["debug"]))
            {
                WriteMessage(200, DescribeReport(hoursReport, weekStart, through, options));
                return;
            }
            byte[] workbook = new DailyLaborReportBL().BuildWorkbook(hoursReport, options);

            // File name requested by MSI: MSI_YYYY-MM-DD.xlsx, dated with the last day included in the file
            // (the newest day tab), not the day it was downloaded.
            string fileName = "MSI_" + through.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".xlsx";

            Response.Clear();
            Response.ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";
            Response.AddHeader("Content-Disposition", "attachment; filename=" + fileName);
            Response.BinaryWrite(workbook);
            Context.ApplicationInstance.CompleteRequest();
        }

        /// <summary>The page has no markup. Rendering nothing keeps stray whitespace out of the .xlsx bytes.</summary>
        protected override void Render(HtmlTextWriter writer)
        {
        }

        protected override bool IsAuthorizedAccess()
        {
            base._isAuthorized = true;

            if (Context.User.IsInRole("TimeClock"))
            {
                base._isAuthorized = false;
            }

            return base.IsAuthorizedAccess();
        }

        private HoursReportData LoadHoursReport(DateTime weekEnding)
        {
            // Same inputs the Hours Report screen uses, so the numbers agree with it.
            HoursReportData hoursReportInput = new HoursReportData();
            hoursReportInput.clientPrefs = _clientPrefs;
            hoursReportInput.ClientID = _clientInfo.ClientID;
            hoursReportInput.RosterEmployeeFlag = true;
            hoursReportInput.StartDateTime = weekEnding.Subtract(GetReportStartOffset(weekEnding));
            hoursReportInput.EndDateTime = DateTime.Parse(
                weekEnding.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture) + " 23:59:59",
                CultureInfo.InvariantCulture);
            // 10000 = the "All Employees" choice on the Hours Report screen. This is a tenure filter:
            // HoursReportDB drops anyone whose first punch is more than DaysWorked days before the week end,
            // so 0 removes every employee.
            hoursReportInput.DaysWorked = 10000;
            hoursReportInput.UseExactTimes = _clientPrefs.UseExactTimes;
            hoursReportInput.ShowAllEmployees = false;

            HoursReportBL hoursReportBL = new HoursReportBL();
            return hoursReportBL.GetHoursReport(
                hoursReportInput,
                Context.User.Identity.Name.ToLowerInvariant(),
                string.Empty,
                true);   // true = msinet_GetHoursReportSummary, the proc that has the duplicate-punch (client_pay) fix; rows are re-sorted anyway
        }

        private const string BuildMarker = "DailyLaborReport build 5 (2026-12-22, file name MSI_YYYY-MM-DD)";

        private string DescribeReport(HoursReportData hoursReport, DateTime weekStart, DateTime through, DailyLaborReportOptions options)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine(BuildMarker);
            sb.AppendLine("Client: " + _clientInfo.ClientID.ToString(CultureInfo.InvariantCulture) + " " + _clientInfo.ClientName);
            sb.AppendLine("Week: " + weekStart.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + " through "
                + through.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + "   Today on server: "
                + DateTime.Now.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
            sb.AppendLine("Rate basis: " + (options.UseBillRate ? "bill" : "pay") + "   Multiplier: "
                + options.RegularMultiplier.ToString(CultureInfo.InvariantCulture) + "   OT multiplier: "
                + options.OTMultiplier.ToString(CultureInfo.InvariantCulture));

            sb.AppendLine("Per-employee multiplier overrides loaded: "
                + (options.MultiplierOverrides == null ? "not loaded (pay basis)" : options.MultiplierOverrides.Count.ToString(CultureInfo.InvariantCulture)));

            int employees = 0;
            int[] withHours = new int[7];
            decimal[] hours = new decimal[7];
            if (hoursReport != null && hoursReport.EmployeeHistoryCollection != null)
            {
                foreach (object item in hoursReport.EmployeeHistoryCollection)
                {
                    MSI.Web.MSINet.BusinessEntities.EmployeeHistory eh = item as MSI.Web.MSINet.BusinessEntities.EmployeeHistory;
                    if (eh == null)
                    {
                        continue;
                    }
                    employees++;
                    MSI.Web.MSINet.BusinessEntities.DailySummary[] days = new MSI.Web.MSINet.BusinessEntities.DailySummary[] { eh.SundaySummary, eh.MondaySummary, eh.TuesdaySummary,
                        eh.WednesdaySummary, eh.ThursdaySummary, eh.FridaySummary, eh.SaturdaySummary };
                    for (int i = 0; i < 7; i++)
                    {
                        if (days[i] != null && days[i].TotalHoursWorked > 0M)
                        {
                            withHours[i]++;
                            hours[i] += days[i].TotalHoursWorked;
                        }
                    }
                }
            }

            sb.AppendLine("Employee rows returned by the Hours Report: " + employees.ToString(CultureInfo.InvariantCulture));
            string[] names = new string[] { "Sun", "Mon", "Tue", "Wed", "Thu", "Fri", "Sat" };
            for (int i = 0; i < 7; i++)
            {
                sb.AppendLine("  " + names[i] + ": " + withHours[i].ToString(CultureInfo.InvariantCulture) + " rows with hours, "
                    + hours[i].ToString("0.00", CultureInfo.InvariantCulture) + " hours");
            }
            return sb.ToString();
        }

        private TimeSpan GetReportStartOffset(DateTime weekEnding)
        {
            if (_clientInfo.ClientID < 325 || _clientInfo.ClientID > 327 || weekEnding < new DateTime(2016, 7, 27))
            {
                return new TimeSpan(6, 0, 0, 0);
            }

            return new TimeSpan(6, 2, 0, 0);
        }

        private bool TryGetDate(string key, out DateTime value)
        {
            value = DateTime.MinValue;
            string raw = Server.UrlDecode(Request.QueryString[key]);
            if (string.IsNullOrEmpty(raw))
            {
                return false;
            }
            return DateTime.TryParse(raw, CultureInfo.InvariantCulture, DateTimeStyles.None, out value);
        }

        private void WriteMessage(int statusCode, string message)
        {
            Response.Clear();
            Response.StatusCode = statusCode;
            Response.TrySkipIisCustomErrors = true;   // show this text, not the IIS error page
            Response.ContentType = "text/plain";
            Response.Write(message);
            Context.ApplicationInstance.CompleteRequest();
        }

        private string SanitizeFileName(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return "Client";
            }

            StringBuilder cleaned = new StringBuilder(value.Length);
            foreach (char character in value)
            {
                cleaned.Append(char.IsLetterOrDigit(character) ? character : '_');
            }

            return cleaned.ToString();
        }
    }
}
