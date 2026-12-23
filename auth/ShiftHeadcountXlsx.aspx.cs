using System;
using System.Globalization;
using System.Web;
using System.Web.UI;
using MSI.Web.MSINet.BusinessLogic;

namespace MSI.Web.MSINet
{
    /// <summary>
    /// Downloads the Shift Headcount workbook for the logged-in client: everyone rostered to the
    /// chosen shift who is on the clock right now.
    ///
    ///   shift   1, 2 or 3 (required)
    ///
    /// Only clients listed in appSettings DailyLaborReport.ClientIds can run it.
    /// </summary>
    public partial class ShiftHeadcountXlsx : BaseMSINetPage
    {
        protected void Page_Load(object sender, EventArgs e)
        {
            if (IsPostBack)
            {
                return;
            }

            if (!DailyLaborReportBL.IsEnabledForClient(_clientInfo.ClientID))
            {
                WriteMessage(403, "The Shift Headcount report is not turned on for this client.");
                return;
            }

            int shiftType;
            string rawShift = Server.UrlDecode(Request.QueryString["shift"]);
            if (string.IsNullOrEmpty(rawShift)
                || !int.TryParse(rawShift, NumberStyles.Integer, CultureInfo.InvariantCulture, out shiftType)
                || shiftType < 1 || shiftType > 3)
            {
                WriteMessage(400, "Missing or invalid shift. Use shift=1, shift=2 or shift=3.");
                return;
            }

            // The web server's clock is Central time, the same as the punch times in the database.
            DateTime now = DateTime.Now;

            int headcount;
            byte[] workbook = new ShiftHeadcountBL().BuildWorkbook(_clientInfo.ClientID, _clientInfo.ClientName, shiftType, now, out headcount);

            string fileName = "MSI_Headcount_" + ShiftHeadcountBL.ShiftName(shiftType).Replace(' ', '_') + "_"
                + now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".xlsx";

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

        private void WriteMessage(int statusCode, string message)
        {
            Response.Clear();
            Response.StatusCode = statusCode;
            Response.TrySkipIisCustomErrors = true;   // show this text, not the IIS error page
            Response.ContentType = "text/plain";
            Response.Write(message);
            Context.ApplicationInstance.CompleteRequest();
        }
    }
}
