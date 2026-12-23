using System;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using MSI.Web.MSINet.Common;
using MSI.Web.MSINet.DataAccess;

/// <summary>
/// Shift Headcount report (Thermoflex, Dec 2026): everyone rostered to one shift who is on the clock
/// at the moment the report is run. Meant to be run about 35 minutes after the shift starts.
///
/// Layout follows the customer's example: title in A1 (merged A1:E1), headers on row 3,
/// Client / ID / Employee Full Name / Reporting Date / Actual In, then a Total row.
///
/// Web.config appSettings:
///   DailyLaborReport.ClientIds   the same list that enables the Daily Labor Report also enables this
///   ShiftHeadcount.ClientLabel   optional text for the Client column (default: the WebTrax client name)
/// </summary>
namespace MSI.Web.MSINet.BusinessLogic
{
    public class ShiftHeadcountBL
    {
        public const string ClientLabelKey = "ShiftHeadcount.ClientLabel";

        /// <summary>
        /// How far back to look for the punch-in. Kept short on purpose: a longer window can reach back to the
        /// person's previous punch-out, which would make the punch count even and drop them from the list.
        /// The report is meant to be run about 35 minutes into the shift; after roughly 5 hours it goes stale.
        /// </summary>
        public const int LookbackHours = 6;

        public static string ShiftName(int shiftType)
        {
            switch (shiftType)
            {
                case 1: return "1st Shift";
                case 2: return "2nd Shift";
                case 3: return "3rd Shift";
                default: return "Shift " + shiftType.ToString(CultureInfo.InvariantCulture);
            }
        }

        public static string ClientLabel(string clientName)
        {
            string configured = ConfigurationManager.AppSettings[ClientLabelKey];
            if (!string.IsNullOrEmpty(configured) && configured.Trim().Length > 0)
            {
                return configured.Trim();
            }
            return clientName == null ? string.Empty : clientName.Trim();
        }

        /// <summary>Builds the workbook and reports how many people are on it.</summary>
        public byte[] BuildWorkbook(int clientId, string clientName, int shiftType, DateTime now, out int headcount)
        {
            List<object[]> people = new DailyLaborReportDB().GetClockedIn(clientId, shiftType, now.AddHours(-LookbackHours), now);
            headcount = people.Count;

            string shiftName = ShiftName(shiftType);
            string label = ClientLabel(clientName);

            XlsxSheet sheet = new XlsxSheet("Headcount - " + shiftName);
            sheet.ColumnWidths = new double[] { 27.9, 9.1, 28.6, 13.7, 9.1 };
            sheet.FreezeRows = 3;
            sheet.MergeRanges.Add("A1:E1");

            sheet.Rows.Add(new XlsxCell[] { XlsxCell.Str("Operator Headcount - " + shiftName, XlsxStyle.Bold) });
            sheet.Rows.Add(new XlsxCell[0]);
            sheet.Rows.Add(new XlsxCell[]
            {
                XlsxCell.Str("Client", XlsxStyle.Bold),
                XlsxCell.Str("ID", XlsxStyle.Bold),
                XlsxCell.Str("Employee Full Name", XlsxStyle.Bold),
                XlsxCell.Str("Reporting Date", XlsxStyle.Bold),
                XlsxCell.Str("Actual In", XlsxStyle.Bold)
            });

            foreach (object[] person in people)
            {
                string aident = (string)person[0];
                string lastName = (string)person[1];
                string firstName = (string)person[2];
                DateTime punchIn = (DateTime)person[3];

                string fullName = lastName;
                if (firstName.Length > 0)
                {
                    fullName = lastName.Length > 0 ? lastName + ", " + firstName : firstName;
                }

                sheet.Rows.Add(new XlsxCell[]
                {
                    XlsxCell.Str(label),
                    XlsxCell.Str(aident),
                    XlsxCell.Str(fullName),
                    XlsxCell.Date(punchIn, XlsxStyle.DateMDY),
                    XlsxCell.Str(punchIn.ToString("h:mm tt", CultureInfo.InvariantCulture))
                });
            }

            sheet.Rows.Add(new XlsxCell[]
            {
                XlsxCell.Str("Total ", XlsxStyle.Bold),
                XlsxCell.Num((decimal)people.Count, XlsxStyle.Bold)
            });

            List<XlsxSheet> sheets = new List<XlsxSheet>();
            sheets.Add(sheet);
            return SimpleXlsxWriter.Write(sheets);
        }
    }
}
