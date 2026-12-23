using System;
using System.Collections;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using MSI.Web.MSINet.BusinessEntities;
using MSI.Web.MSINet.Common;

/// <summary>
/// Daily Labor Report (first built for Thermoflex, Dec 2026).
///
/// One workbook per week:
///   - one tab per day, holding ONLY the employees who have hours on that day
///   - a "Weekly Summary" tab last, which is the sum of the day tabs in the file
///
/// Hours come from the same HoursReport object the Weekly Hours Report screen uses, so
/// rounding, breaks and the regular/overtime totals match that screen. The weekly regular
/// hours are handed out to the days in date order; whatever is left on a day is overtime.
///
/// Web.config appSettings:
///   DailyLaborReport.ClientIds  comma-separated client ids that may run the report (empty = nobody)
///   DailyLaborReport.RateBasis  "bill" (default) or "pay"
/// </summary>
namespace MSI.Web.MSINet.BusinessLogic
{
    public class DailyLaborReportOptions
    {
        public string Facility = "MSI Staff";
        public bool UseBillRate = true;
        public decimal RegularMultiplier = 0M;
        public decimal OTMultiplier = 0M;
        /// <summary>
        /// Per-employee multipliers (client_multiplier_override), keyed by Aident number: { regular, overtime }.
        /// An employee listed here is billed at these instead of the client multipliers, as invoices do.
        /// </summary>
        public Dictionary<string, decimal[]> MultiplierOverrides = null;
        /// <summary>First day of the client's week (date only).</summary>
        public DateTime WeekStart;
        /// <summary>Last day to include (date only). Days after this get no tab.</summary>
        public DateTime ThroughDate;
    }

    public class DailyLaborReportBL
    {
        public const string ClientIdsKey = "DailyLaborReport.ClientIds";
        public const string RateBasisKey = "DailyLaborReport.RateBasis";
        public const string SummarySheetName = "Weekly Summary";

        private const decimal StandardWeeklyRegularHours = 40M;

        private static readonly string[] Headers = new string[]
        {
            "Facility    (G1)", "Job         (G3)", "Employee", "Week Of", "Week Day",
            "Hourly Rate #1", "Hourly Rate #2", "Hourly Rate #3", "Shift Number",
            "Sunday", "Monday", "Tuesday", "Wednesday", "Thursday", "Friday", "Saturday",
            "Reg. Hrs", "OT-1", "OT-2", "Total Hrs", "Reg. Pay", "OT1 Pay", "OT2 Pay"
        };

        // Column widths copied from the customer's example file (A, B, C, E, F were widened there).
        private static readonly double[] ColumnWidths = new double[] { 25, 39.5547, 25, 0, 25, 25 };

        private class LaborRow
        {
            public int EmployeeId;
            public string Employee = string.Empty;
            public string Job = string.Empty;
            public string Shift = string.Empty;
            public decimal Rate1;
            public decimal Rate2;
            public decimal Rate3;
            public DateTime WorkDate;
            public decimal[] DayHours = new decimal[7];   // index = (int)DayOfWeek, Sunday = 0
            public decimal Reg;
            public decimal OT1;
            public decimal OT2;
            public decimal Total;
            public decimal RegPay;
            public decimal OT1Pay;
            public decimal OT2Pay;
        }

        /// <summary>True when the client id is listed in appSettings DailyLaborReport.ClientIds.</summary>
        public static bool IsEnabledForClient(int clientId)
        {
            string raw = ConfigurationManager.AppSettings[ClientIdsKey];
            if (string.IsNullOrEmpty(raw))
            {
                return false;
            }

            string[] parts = raw.Split(new char[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string part in parts)
            {
                int id;
                if (int.TryParse(part.Trim(), NumberStyles.Integer, CultureInfo.InvariantCulture, out id) && id == clientId)
                {
                    return true;
                }
            }
            return false;
        }

        /// <summary>Bill rate unless appSettings DailyLaborReport.RateBasis is "pay".</summary>
        public static bool UseBillRate()
        {
            string raw = ConfigurationManager.AppSettings[RateBasisKey];
            if (string.IsNullOrEmpty(raw))
            {
                return true;
            }
            return !raw.Trim().Equals("pay", StringComparison.OrdinalIgnoreCase);
        }

        public byte[] BuildWorkbook(HoursReport hoursReport, DailyLaborReportOptions options)
        {
            if (hoursReport == null)
            {
                throw new ArgumentNullException("hoursReport");
            }
            if (options == null)
            {
                throw new ArgumentNullException("options");
            }

            DateTime weekStart = options.WeekStart.Date;
            DateTime through = options.ThroughDate.Date;
            if (through > weekStart.AddDays(6))
            {
                through = weekStart.AddDays(6);
            }

            List<LaborRow> allRows = new List<LaborRow>();
            if (hoursReport.EmployeeHistoryCollection != null)
            {
                foreach (object item in hoursReport.EmployeeHistoryCollection)
                {
                    EmployeeHistory employeeHistory = item as EmployeeHistory;
                    if (employeeHistory != null)
                    {
                        AddEmployeeRows(allRows, employeeHistory, options, weekStart, through);
                    }
                }
            }

            List<XlsxSheet> sheets = new List<XlsxSheet>();

            // One tab per day. A day nobody worked gets no tab, except the last day asked for,
            // so the newest tab is always present even when it is empty.
            for (DateTime day = weekStart; day <= through; day = day.AddDays(1))
            {
                List<LaborRow> dayRows = new List<LaborRow>();
                foreach (LaborRow row in allRows)
                {
                    if (row.WorkDate == day)
                    {
                        dayRows.Add(row);
                    }
                }

                if (dayRows.Count == 0 && day != through)
                {
                    continue;
                }

                dayRows.Sort(CompareRows);
                XlsxSheet sheet = NewSheet(day.ToString("ddd MM-dd-yy", CultureInfo.InvariantCulture));
                foreach (LaborRow row in dayRows)
                {
                    sheet.Rows.Add(BuildCells(row, options.Facility, weekStart, row.WorkDate, XlsxStyle.General));
                }
                sheets.Add(sheet);
            }

            sheets.Add(BuildSummarySheet(allRows, options.Facility, weekStart, through));
            return SimpleXlsxWriter.Write(sheets);
        }

        private static XlsxSheet NewSheet(string name)
        {
            XlsxSheet sheet = new XlsxSheet(name);
            sheet.ColumnWidths = ColumnWidths;

            XlsxCell[] header = new XlsxCell[Headers.Length];
            for (int i = 0; i < Headers.Length; i++)
            {
                header[i] = XlsxCell.Str(Headers[i], XlsxStyle.Bold);
            }
            sheet.Rows.Add(header);
            return sheet;
        }

        private void AddEmployeeRows(List<LaborRow> rows, EmployeeHistory employeeHistory, DailyLaborReportOptions options,
            DateTime weekStart, DateTime through)
        {
            // Regular hours for the week as the Hours Report worked them out.
            decimal remainingRegular = employeeHistory.TotalRegularHours;
            if (remainingRegular <= 0M && employeeHistory.TotalOTHours <= 0M)
            {
                // The report did not fill in the weekly split for this row; fall back to a plain 40-hour week.
                remainingRegular = StandardWeeklyRegularHours;
            }
            if (remainingRegular < 0M)
            {
                remainingRegular = 0M;
            }

            decimal payRate = employeeHistory.GetEmployeePayRate();
            decimal rate1;
            decimal rate2;
            decimal rate3;
            if (options.UseBillRate)
            {
                decimal regularMultiplier = options.RegularMultiplier;
                decimal otMultiplier = options.OTMultiplier;

                // Employee-specific multipliers replace the client ones (same as msinet_CreateInvoiceDetail).
                decimal[] employeeMultipliers;
                string aident = GetAident(employeeHistory);
                if (options.MultiplierOverrides != null && aident.Length > 0
                    && options.MultiplierOverrides.TryGetValue(aident, out employeeMultipliers))
                {
                    if (employeeMultipliers[0] > 0M)
                    {
                        regularMultiplier = employeeMultipliers[0];
                    }
                    if (employeeMultipliers[1] > 0M)
                    {
                        otMultiplier = employeeMultipliers[1];
                    }
                }

                // Same arithmetic as InvoiceDetail.CalculateTotalBilling().
                rate1 = Round2(payRate * regularMultiplier);
                rate2 = Round2(payRate * otMultiplier * 1.5M);
                rate3 = Round2(payRate * otMultiplier * 2M);
            }
            else
            {
                rate1 = Round2(payRate);
                rate2 = Round2(payRate * 1.5M);
                rate3 = Round2(payRate * 2M);
            }

            string jobCode = employeeHistory.GetEmployeeJobCode();
            string employeeName = BuildEmployeeName(employeeHistory);

            for (int i = 0; i < 7; i++)
            {
                DateTime day = weekStart.AddDays(i);
                DailySummary summary = GetSummary(employeeHistory, day.DayOfWeek);
                if (summary == null || summary.WorkSummaries == null || summary.WorkSummaries.Count == 0 || summary.TotalHoursWorked <= 0M)
                {
                    continue;
                }

                decimal hours = summary.TotalHoursWorked;
                decimal regular = Math.Min(remainingRegular, hours);
                decimal overtime = hours - regular;
                remainingRegular -= regular;

                // Later days still had to use up regular hours above, but they get no row yet.
                if (day > through)
                {
                    continue;
                }

                EmployeeWorkSummary workSummary = summary.WorkSummaries[0] as EmployeeWorkSummary;
                string department = string.Empty;
                string shift = string.Empty;
                if (workSummary != null)
                {
                    if (workSummary.DepartmentInfo != null && workSummary.DepartmentInfo.DepartmentName != null)
                    {
                        department = workSummary.DepartmentInfo.DepartmentName.Trim();
                    }
                    if (workSummary.ShiftTypeInfo != null)
                    {
                        shift = workSummary.ShiftTypeInfo.ShiftTypeId.ToString(CultureInfo.InvariantCulture);
                    }
                }

                LaborRow row = new LaborRow();
                row.EmployeeId = employeeHistory.EmployeeID;
                row.Employee = employeeName;
                row.Job = BuildJob(jobCode, department);
                row.Shift = shift;
                row.Rate1 = rate1;
                row.Rate2 = rate2;
                row.Rate3 = rate3;
                row.WorkDate = day;
                row.DayHours[(int)day.DayOfWeek] = Round2(hours);
                row.Reg = Round2(regular);
                row.OT1 = Round2(overtime);
                row.OT2 = 0M;                       // WebTrax has no double-time bucket
                row.Total = Round2(hours);
                row.RegPay = Round2(regular * rate1);
                row.OT1Pay = Round2(overtime * rate2);
                row.OT2Pay = 0M;
                rows.Add(row);
            }
        }

        /// <summary>The summary is built from the day rows, so it always equals the sum of the tabs.</summary>
        private XlsxSheet BuildSummarySheet(List<LaborRow> allRows, string facility, DateTime weekStart, DateTime through)
        {
            Dictionary<string, LaborRow> byKey = new Dictionary<string, LaborRow>();
            List<LaborRow> summaryRows = new List<LaborRow>();

            foreach (LaborRow row in allRows)
            {
                string key = row.EmployeeId.ToString(CultureInfo.InvariantCulture) + "|" + row.Employee + "|" + row.Job + "|" + row.Shift + "|"
                    + row.Rate1.ToString(CultureInfo.InvariantCulture);

                LaborRow total;
                if (!byKey.TryGetValue(key, out total))
                {
                    total = new LaborRow();
                    total.EmployeeId = row.EmployeeId;
                    total.Employee = row.Employee;
                    total.Job = row.Job;
                    total.Shift = row.Shift;
                    total.Rate1 = row.Rate1;
                    total.Rate2 = row.Rate2;
                    total.Rate3 = row.Rate3;
                    total.WorkDate = through;
                    byKey.Add(key, total);
                    summaryRows.Add(total);
                }

                Accumulate(total, row);
            }

            summaryRows.Sort(CompareRows);

            XlsxSheet sheet = NewSheet(SummarySheetName);
            LaborRow grand = new LaborRow();
            foreach (LaborRow row in summaryRows)
            {
                sheet.Rows.Add(BuildCells(row, facility, weekStart, through, XlsxStyle.General));
                Accumulate(grand, row);
            }

            XlsxCell[] totalCells = new XlsxCell[Headers.Length];
            for (int i = 0; i < totalCells.Length; i++)
            {
                totalCells[i] = XlsxCell.Empty();
            }
            totalCells[0] = XlsxCell.Str("TOTAL", XlsxStyle.Bold);
            FillAmounts(totalCells, grand, XlsxStyle.Bold);
            sheet.Rows.Add(totalCells);

            return sheet;
        }

        private static void Accumulate(LaborRow target, LaborRow source)
        {
            for (int i = 0; i < 7; i++)
            {
                target.DayHours[i] += source.DayHours[i];
            }
            target.Reg += source.Reg;
            target.OT1 += source.OT1;
            target.OT2 += source.OT2;
            target.Total += source.Total;
            target.RegPay += source.RegPay;
            target.OT1Pay += source.OT1Pay;
            target.OT2Pay += source.OT2Pay;
        }

        /// <summary>
        /// Cell types follow the customer's example: rates, shift and "Week Of" are text,
        /// "Week Day" is a real date, hours and pay are numbers.
        /// </summary>
        private static XlsxCell[] BuildCells(LaborRow row, string facility, DateTime weekStart, DateTime weekDay, XlsxStyle amountStyle)
        {
            XlsxCell[] cells = new XlsxCell[Headers.Length];
            cells[0] = XlsxCell.Str(facility);
            cells[1] = XlsxCell.Str(row.Job);
            cells[2] = XlsxCell.Str(row.Employee);
            cells[3] = XlsxCell.Str(weekStart.ToString("M/d/yyyy", CultureInfo.InvariantCulture));
            cells[4] = XlsxCell.Date(weekDay);
            cells[5] = XlsxCell.Str(row.Rate1.ToString("0.0000000", CultureInfo.InvariantCulture));
            cells[6] = XlsxCell.Str(row.Rate2.ToString("0.0000000", CultureInfo.InvariantCulture));
            cells[7] = XlsxCell.Str(row.Rate3.ToString("0.0000000", CultureInfo.InvariantCulture));
            cells[8] = XlsxCell.Str(row.Shift);
            FillAmounts(cells, row, amountStyle);
            return cells;
        }

        /// <summary>Columns J-W: Sunday..Saturday, Reg, OT-1, OT-2, Total, Reg Pay, OT1 Pay, OT2 Pay.</summary>
        private static void FillAmounts(XlsxCell[] cells, LaborRow row, XlsxStyle style)
        {
            for (int i = 0; i < 7; i++)
            {
                cells[9 + i] = XlsxCell.Num(row.DayHours[i], style);
            }
            cells[16] = XlsxCell.Num(row.Reg, style);
            cells[17] = XlsxCell.Num(row.OT1, style);
            cells[18] = XlsxCell.Num(row.OT2, style);
            cells[19] = XlsxCell.Num(row.Total, style);
            cells[20] = XlsxCell.Num(row.RegPay, style);
            cells[21] = XlsxCell.Num(row.OT1Pay, style);
            cells[22] = XlsxCell.Num(row.OT2Pay, style);
        }

        private static int CompareRows(LaborRow left, LaborRow right)
        {
            int result = string.Compare(left.Job, right.Job, StringComparison.OrdinalIgnoreCase);
            if (result != 0)
            {
                return result;
            }
            result = string.Compare(left.Employee, right.Employee, StringComparison.OrdinalIgnoreCase);
            if (result != 0)
            {
                return result;
            }
            result = left.EmployeeId.CompareTo(right.EmployeeId);
            if (result != 0)
            {
                return result;
            }
            return string.Compare(left.Shift, right.Shift, StringComparison.OrdinalIgnoreCase);
        }

        private static DailySummary GetSummary(EmployeeHistory employeeHistory, DayOfWeek day)
        {
            switch (day)
            {
                case DayOfWeek.Sunday: return employeeHistory.SundaySummary;
                case DayOfWeek.Monday: return employeeHistory.MondaySummary;
                case DayOfWeek.Tuesday: return employeeHistory.TuesdaySummary;
                case DayOfWeek.Wednesday: return employeeHistory.WednesdaySummary;
                case DayOfWeek.Thursday: return employeeHistory.ThursdaySummary;
                case DayOfWeek.Friday: return employeeHistory.FridaySummary;
                default: return employeeHistory.SaturdaySummary;
            }
        }

        /// <summary>
        /// Customer format is "502 (MANUFACTURING OPERATOR) []": their job number, then the title.
        /// Thermoflex job codes are entered in WebTrax as "502 Manufacturing Operator", so a job code that
        /// starts with a number is split into number + title. A job code with no leading number is used
        /// as the number with the department name as the title. With no job code, the department name is used.
        /// </summary>
        private static string BuildJob(string jobCode, string department)
        {
            string code = jobCode == null ? string.Empty : jobCode.Trim();
            string title = department == null ? string.Empty : department.Trim().ToUpperInvariant();

            if (code.Length == 0 || code.Equals("NA", StringComparison.OrdinalIgnoreCase))
            {
                return title;
            }

            // "502 Manufacturing Operator" -> "502 (MANUFACTURING OPERATOR) []"
            int space = code.IndexOf(' ');
            if (space > 0 && space < code.Length - 1 && IsAllDigits(code.Substring(0, space)))
            {
                return code.Substring(0, space) + " (" + code.Substring(space + 1).Trim().ToUpperInvariant() + ") []";
            }

            if (title.Length == 0)
            {
                return code;
            }
            return code + " (" + title + ") []";
        }

        private static bool IsAllDigits(string value)
        {
            if (string.IsNullOrEmpty(value))
            {
                return false;
            }
            foreach (char ch in value)
            {
                if (ch < '0' || ch > '9')
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Aident number without the two-letter badge prefix. The Hours Report only fills the badge
        /// ("TQ511719"), so strip its first two characters, the same way the invoice procedure does.
        /// </summary>
        private static string GetAident(EmployeeHistory employeeHistory)
        {
            string aident = employeeHistory.AIdentNumber == null ? string.Empty : employeeHistory.AIdentNumber.Trim();
            if (aident.Length > 0)
            {
                return aident;
            }

            string badge = employeeHistory.TempNumber == null ? string.Empty : employeeHistory.TempNumber.Trim();
            return badge.Length > 2 ? badge.Substring(2) : string.Empty;
        }

        private static string BuildEmployeeName(EmployeeHistory employeeHistory)
        {
            string first = employeeHistory.FirstName == null ? string.Empty : employeeHistory.FirstName.Trim();
            string last = employeeHistory.LastName == null ? string.Empty : employeeHistory.LastName.Trim();

            if (first.Length == 0)
            {
                return last;
            }
            if (last.Length == 0)
            {
                return first;
            }
            return last + ", " + first;
        }

        private static decimal Round2(decimal value)
        {
            return Math.Round(value, 2, MidpointRounding.AwayFromZero);
        }
    }
}
