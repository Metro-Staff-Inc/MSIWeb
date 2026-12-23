using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using Microsoft.Practices.EnterpriseLibrary.Data;

/// <summary>
/// Data access for the Daily Labor Report. Read-only.
/// </summary>
namespace MSI.Web.MSINet.DataAccess
{
    public class DailyLaborReportDB
    {
        /// <summary>
        /// Per-employee billing multipliers from client_multiplier_override, keyed by Aident number.
        /// Value is { regular multiplier, overtime multiplier }.
        ///
        /// Rules: rows marked void are skipped; rows whose effective_dt is after asOf are skipped;
        /// when an employee has more than one row left, the one with the latest effective_dt wins.
        /// </summary>
        public Dictionary<string, decimal[]> GetMultiplierOverrides(int clientId, DateTime asOf)
        {
            Dictionary<string, decimal[]> result = new Dictionary<string, decimal[]>(StringComparer.OrdinalIgnoreCase);

            Database dbSvc = DatabaseFactory.CreateDatabase();
            string sql =
                "SELECT aident_number, reg_multiplier, ot_multiplier " +
                "FROM client_multiplier_override " +
                "WHERE client_id = @clientId AND ISNULL([void], 0) = 0 AND effective_dt <= @asOf " +
                "ORDER BY effective_dt ASC, client_multiplier_override_id ASC";

            using (DbCommand cmd = dbSvc.GetSqlStringCommand(sql))
            {
                cmd.CommandTimeout = 60;
                dbSvc.AddInParameter(cmd, "@clientId", DbType.Int32, clientId);
                dbSvc.AddInParameter(cmd, "@asOf", DbType.DateTime, asOf);

                using (IDataReader dr = dbSvc.ExecuteReader(cmd))
                {
                    while (dr.Read())
                    {
                        if (dr.IsDBNull(0))
                        {
                            continue;
                        }

                        string aident = Convert.ToString(dr.GetValue(0)).Trim();
                        if (aident.Length == 0)
                        {
                            continue;
                        }

                        decimal regular = dr.IsDBNull(1) ? 0M : Convert.ToDecimal(dr.GetValue(1));
                        decimal overtime = dr.IsDBNull(2) ? 0M : Convert.ToDecimal(dr.GetValue(2));

                        // Rows arrive oldest first, so a later row for the same employee replaces the earlier one.
                        result[aident] = new decimal[] { regular, overtime };
                    }
                }
            }

            return result;
        }

        /// <summary>
        /// Who is on the clock right now for one shift at one client (Shift Headcount report).
        ///
        /// A person is listed when they are rostered at the client on a shift of the given type and have an
        /// ODD number of punches between windowStart and now, i.e. their latest punch is a punch-in with no
        /// punch-out after it. WebTrax has no in/out flag on a punch; it pairs punches in time order, so
        /// odd-count is the same test the Hours Report effectively applies. Deleted punches are ignored.
        ///
        /// Returns one row per employee: { aident, last name, first name, first punch in the window }.
        /// The first punch is their arrival; a later punch-in after a short break is not what "Actual In" means.
        /// </summary>
        public List<object[]> GetClockedIn(int clientId, int shiftType, DateTime windowStart, DateTime now)
        {
            List<object[]> result = new List<object[]>();

            Database dbSvc = DatabaseFactory.CreateDatabase();
            string sql =
                "SELECT e.aident_number, MAX(e.last_name) AS last_name, MAX(e.first_name) AS first_name, MIN(ep.punch_dt) AS first_punch " +
                "FROM client_roster cr " +
                "JOIN shift s ON s.shift_id = cr.shift_id " +
                "JOIN employee e ON e.employee_id = cr.employee_id " +
                "JOIN employee_punch ep ON ep.client_roster_id = cr.client_roster_id " +
                "    AND ep.punch_dt >= @windowStart AND ep.punch_dt <= @now " +
                "WHERE cr.client_id = @clientId AND s.shift_type = @shiftType " +
                "  AND ISNULL(cr.deleted, 0) = 0 AND ISNULL(ep.deleted, 0) = 0 " +
                "GROUP BY e.employee_id, e.aident_number " +
                "HAVING COUNT(*) % 2 = 1 " +
                "ORDER BY e.aident_number";

            using (DbCommand cmd = dbSvc.GetSqlStringCommand(sql))
            {
                cmd.CommandTimeout = 120;
                dbSvc.AddInParameter(cmd, "@clientId", DbType.Int32, clientId);
                dbSvc.AddInParameter(cmd, "@shiftType", DbType.Int32, shiftType);
                dbSvc.AddInParameter(cmd, "@windowStart", DbType.DateTime, windowStart);
                dbSvc.AddInParameter(cmd, "@now", DbType.DateTime, now);

                using (IDataReader dr = dbSvc.ExecuteReader(cmd))
                {
                    while (dr.Read())
                    {
                        object[] row = new object[4];
                        row[0] = dr.IsDBNull(0) ? string.Empty : Convert.ToString(dr.GetValue(0)).Trim();
                        row[1] = dr.IsDBNull(1) ? string.Empty : Convert.ToString(dr.GetValue(1)).Trim();
                        row[2] = dr.IsDBNull(2) ? string.Empty : Convert.ToString(dr.GetValue(2)).Trim();
                        row[3] = dr.GetDateTime(3);
                        result.Add(row);
                    }
                }
            }

            return result;
        }
    }
}
