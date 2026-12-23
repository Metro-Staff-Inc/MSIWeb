using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using Microsoft.Practices.EnterpriseLibrary.Data;

/// <summary>
/// Data access for the Create/Modify Clients page (auth/ClientInfo.aspx).
/// Reads are plain parameterised SELECTs. Every write goes through a msinet_ClientSetup_* procedure
/// (see ClientSetupProcs.sql in the site root).
/// </summary>
namespace MSI.Web.MSINet.DataAccess
{
    public class ClientSetupDB
    {
        /// <summary>Every client, including inactive ones: { client_id (int), client_name (string), is_active (bool) }.</summary>
        public List<object[]> GetAllClients()
        {
            List<object[]> result = new List<object[]>();
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetSqlStringCommand(
                "SELECT client_id, client_name, is_active FROM client ORDER BY client_name"))
            {
                using (IDataReader dr = dbSvc.ExecuteReader(cmd))
                {
                    while (dr.Read())
                    {
                        result.Add(new object[] { dr.GetInt32(0), Convert.ToString(dr.GetValue(1)), !dr.IsDBNull(2) && Convert.ToBoolean(dr.GetValue(2)) });
                    }
                }
            }
            return result;
        }

        /// <summary>Next free client id below 1000 (a few old clients use much higher numbers that should not drive the sequence).</summary>
        public int SuggestNextClientId()
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetSqlStringCommand(
                "SELECT ISNULL(MAX(client_id), 0) + 1 FROM client WHERE client_id < 1000"))
            {
                return Convert.ToInt32(dbSvc.ExecuteScalar(cmd));
            }
        }

        /// <summary>{ client_name, emp_id_prefix, is_active } or null when the client does not exist.</summary>
        public object[] GetClient(int clientId)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetSqlStringCommand(
                "SELECT client_name, emp_id_prefix, is_active FROM client WHERE client_id = @clientId"))
            {
                dbSvc.AddInParameter(cmd, "@clientId", DbType.Int32, clientId);
                using (IDataReader dr = dbSvc.ExecuteReader(cmd))
                {
                    if (dr.Read())
                    {
                        return new object[]
                        {
                            Convert.ToString(dr.GetValue(0)),
                            Convert.ToString(dr.GetValue(1)).Trim(),
                            !dr.IsDBNull(2) && Convert.ToBoolean(dr.GetValue(2))
                        };
                    }
                }
            }
            return null;
        }

        /// <summary>
        /// One location of a client as 10 strings: name, address 1, address 2, city, state, zip, zip+4,
        /// phone area, phone prefix, phone last 4. Null when the client has no such location yet.
        /// </summary>
        public string[] GetLocation(int clientId, int locationId)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetSqlStringCommand(
                "SELECT location_name, location_address_1, location_address_2, location_city, location_state, " +
                "location_zip, location_zip_4, location_phone_area, location_phone_prefix, location_phone_last4 " +
                "FROM client_location WHERE client_id = @clientId AND location_id = @locationId"))
            {
                dbSvc.AddInParameter(cmd, "@clientId", DbType.Int32, clientId);
                dbSvc.AddInParameter(cmd, "@locationId", DbType.Int32, locationId);
                using (IDataReader dr = dbSvc.ExecuteReader(cmd))
                {
                    if (dr.Read())
                    {
                        string[] values = new string[10];
                        for (int i = 0; i < 10; i++)
                        {
                            values[i] = dr.IsDBNull(i) ? string.Empty : Convert.ToString(dr.GetValue(i)).Trim();
                        }
                        return values;
                    }
                }
            }
            return null;
        }

        /// <summary>How many locations the client has other than the given one (they are not editable on the page yet).</summary>
        public int CountOtherLocations(int clientId, int locationId)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetSqlStringCommand(
                "SELECT COUNT(*) FROM client_location WHERE client_id = @clientId AND location_id <> @locationId"))
            {
                dbSvc.AddInParameter(cmd, "@clientId", DbType.Int32, clientId);
                dbSvc.AddInParameter(cmd, "@locationId", DbType.Int32, locationId);
                return Convert.ToInt32(dbSvc.ExecuteScalar(cmd));
            }
        }

        /// <summary>Returns the procedure's RETURN code (0 = ok; see ClientSetupProcs.sql for the others).</summary>
        public int CreateClient(int clientId, string clientName, string prefix, int templateClientId, string createdByUser)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_ClientSetup_CreateClient"))
            {
                dbSvc.AddInParameter(cmd, "@client_id", DbType.Int32, clientId);
                dbSvc.AddInParameter(cmd, "@client_name", DbType.String, clientName);
                dbSvc.AddInParameter(cmd, "@emp_id_prefix", DbType.AnsiStringFixedLength, prefix);
                dbSvc.AddInParameter(cmd, "@template_client_id", DbType.Int32, templateClientId);
                dbSvc.AddInParameter(cmd, "@created_by_user", DbType.String, createdByUser);
                return ExecuteForReturnCode(dbSvc, cmd);
            }
        }

        public int UpdateClient(int clientId, string clientName, string prefix, bool isActive)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_ClientSetup_UpdateClient"))
            {
                dbSvc.AddInParameter(cmd, "@client_id", DbType.Int32, clientId);
                dbSvc.AddInParameter(cmd, "@client_name", DbType.String, clientName);
                dbSvc.AddInParameter(cmd, "@emp_id_prefix", DbType.AnsiStringFixedLength, prefix);
                dbSvc.AddInParameter(cmd, "@is_active", DbType.Boolean, isActive);
                return ExecuteForReturnCode(dbSvc, cmd);
            }
        }

        /// <summary>location: the same 10 strings GetLocation returns.</summary>
        public int SaveLocation(int clientId, int locationId, string[] location)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_ClientSetup_SaveLocation"))
            {
                dbSvc.AddInParameter(cmd, "@client_id", DbType.Int32, clientId);
                dbSvc.AddInParameter(cmd, "@location_id", DbType.Int32, locationId);
                dbSvc.AddInParameter(cmd, "@location_name", DbType.String, location[0]);
                dbSvc.AddInParameter(cmd, "@address_1", DbType.String, location[1]);
                dbSvc.AddInParameter(cmd, "@address_2", DbType.String, location[2]);
                dbSvc.AddInParameter(cmd, "@city", DbType.String, location[3]);
                dbSvc.AddInParameter(cmd, "@state", DbType.String, location[4]);
                dbSvc.AddInParameter(cmd, "@zip", DbType.String, location[5]);
                dbSvc.AddInParameter(cmd, "@zip_4", DbType.String, location[6]);
                dbSvc.AddInParameter(cmd, "@phone_area", DbType.String, location[7]);
                dbSvc.AddInParameter(cmd, "@phone_prefix", DbType.String, location[8]);
                dbSvc.AddInParameter(cmd, "@phone_last4", DbType.String, location[9]);
                return ExecuteForReturnCode(dbSvc, cmd);
            }
        }

        // ------------------------------------------------------------------ stage 2: multipliers and access

        /// <summary>{ multiplier (decimal), ot_multiplier (decimal), effective_dt (DateTime) } or null when the client has none.</summary>
        public object[] GetMultiplier(int clientId)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetSqlStringCommand(
                "SELECT TOP 1 multiplier, ot_multiplier, effective_dt FROM client_multiplier WHERE client_id = @clientId ORDER BY effective_dt DESC"))
            {
                dbSvc.AddInParameter(cmd, "@clientId", DbType.Int32, clientId);
                using (IDataReader dr = dbSvc.ExecuteReader(cmd))
                {
                    if (dr.Read())
                    {
                        return new object[] { Convert.ToDecimal(dr.GetValue(0)), Convert.ToDecimal(dr.GetValue(1)), dr.GetDateTime(2) };
                    }
                }
            }
            return null;
        }

        /// <summary>Per-employee multipliers that are not void, with the employee's name, for the grid.</summary>
        public DataTable GetMultiplierOverrides(int clientId)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetSqlStringCommand(
                "SELECT o.client_multiplier_override_id, o.aident_number, " +
                "       ISNULL((SELECT TOP 1 e.last_name + ', ' + e.first_name FROM employee e WHERE e.aident_number = o.aident_number), '') AS employee_name, " +
                "       o.reg_multiplier, o.ot_multiplier, o.effective_dt " +
                "FROM client_multiplier_override o " +
                "WHERE o.client_id = @clientId AND ISNULL(o.[void], 0) = 0 " +
                "ORDER BY o.aident_number, o.effective_dt"))
            {
                dbSvc.AddInParameter(cmd, "@clientId", DbType.Int32, clientId);
                return dbSvc.ExecuteDataSet(cmd).Tables[0];
            }
        }

        /// <summary>Logins that can see the client: UserName, preferred_client.</summary>
        public DataTable GetClientUsers(int clientId)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetSqlStringCommand(
                "SELECT u.UserName, m.preferred_client " +
                "FROM client_membership m JOIN aspnet_Users u ON u.UserId = m.UserId " +
                "WHERE m.client_id = @clientId ORDER BY u.UserName"))
            {
                dbSvc.AddInParameter(cmd, "@clientId", DbType.Int32, clientId);
                return dbSvc.ExecuteDataSet(cmd).Tables[0];
            }
        }

        public int SaveMultiplier(int clientId, decimal multiplier, decimal otMultiplier, DateTime effective)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_ClientSetup_SaveMultiplier"))
            {
                dbSvc.AddInParameter(cmd, "@client_id", DbType.Int32, clientId);
                dbSvc.AddInParameter(cmd, "@multiplier", DbType.Decimal, multiplier);
                dbSvc.AddInParameter(cmd, "@ot_multiplier", DbType.Decimal, otMultiplier);
                dbSvc.AddInParameter(cmd, "@effective_dt", DbType.DateTime, effective);
                return ExecuteForReturnCode(dbSvc, cmd);
            }
        }

        public int AddMultiplierOverride(int clientId, string aident, decimal regMultiplier, decimal otMultiplier, DateTime effective)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_ClientSetup_AddMultiplierOverride"))
            {
                dbSvc.AddInParameter(cmd, "@client_id", DbType.Int32, clientId);
                dbSvc.AddInParameter(cmd, "@aident_number", DbType.String, aident);
                dbSvc.AddInParameter(cmd, "@reg_multiplier", DbType.Decimal, regMultiplier);
                dbSvc.AddInParameter(cmd, "@ot_multiplier", DbType.Decimal, otMultiplier);
                dbSvc.AddInParameter(cmd, "@effective_dt", DbType.DateTime, effective);
                return ExecuteForReturnCode(dbSvc, cmd);
            }
        }

        public int VoidMultiplierOverride(int clientId, int overrideId)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_ClientSetup_VoidMultiplierOverride"))
            {
                dbSvc.AddInParameter(cmd, "@client_id", DbType.Int32, clientId);
                dbSvc.AddInParameter(cmd, "@override_id", DbType.Int32, overrideId);
                return ExecuteForReturnCode(dbSvc, cmd);
            }
        }

        /// <summary>True when the login already has a membership row for the client.</summary>
        public bool UserHasClient(string userName, int clientId)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetSqlStringCommand(
                "SELECT COUNT(*) FROM client_membership m JOIN aspnet_Users u ON u.UserId = m.UserId " +
                "WHERE m.client_id = @clientId AND u.LoweredUserName = LOWER(@userName)"))
            {
                dbSvc.AddInParameter(cmd, "@clientId", DbType.Int32, clientId);
                dbSvc.AddInParameter(cmd, "@userName", DbType.String, userName);
                return Convert.ToInt32(dbSvc.ExecuteScalar(cmd)) > 0;
            }
        }

        // ------------------------------------------------------------------ stage 3: departments and shifts

        /// <summary>Every shift the client has, with its department and times, for the grid.</summary>
        public DataTable GetShifts(int clientId)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetSqlStringCommand(
                "SELECT csl.shift_id, csl.department_id, ISNULL(d.department_name, '') AS department_name, " +
                "       ISNULL(s.shift_desc, '') AS shift_desc, s.shift_type, csl.location_id, " +
                "       csl.shift_start_time, csl.shift_end_time, csl.shift_break_hours, " +
                "       ISNULL(csl.tracking_start_time, '') AS tracking_start_time, ISNULL(csl.tracking_end_time, '') AS tracking_end_time, " +
                "       csl.tracking_multi_day, ISNULL(csl.[void], 0) AS is_void " +
                "FROM client_shift_location csl " +
                "LEFT JOIN shift s ON s.shift_id = csl.shift_id " +
                "LEFT JOIN department d ON d.department_id = csl.department_id " +
                "WHERE csl.client_id = @clientId " +
                "ORDER BY d.department_name, s.shift_type, csl.shift_id"))
            {
                dbSvc.AddInParameter(cmd, "@clientId", DbType.Int32, clientId);
                return dbSvc.ExecuteDataSet(cmd).Tables[0];
            }
        }

        /// <summary>The shift numbers WebTrax knows (1st, 2nd, 3rd, ...): shift_type, shift_name.</summary>
        public DataTable GetShiftTypes()
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetSqlStringCommand(
                "SELECT shift_type, MIN(shift_name) AS shift_name FROM shift_type GROUP BY shift_type ORDER BY shift_type"))
            {
                return dbSvc.ExecuteDataSet(cmd).Tables[0];
            }
        }

        /// <summary>
        /// Adds a shift (and a new department when departmentId is 0). Returns the procedure's RETURN code;
        /// newIds receives { department id, shift id } when it is 0.
        /// </summary>
        public int AddShift(int clientId, int locationId, int departmentId, string departmentName, string shiftDesc, int shiftType,
            string start, string end, decimal breakHours, string trackingStart, string trackingEnd, bool multiDay, out int[] newIds)
        {
            newIds = new int[] { 0, 0 };
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_ClientSetup_AddShift"))
            {
                dbSvc.AddInParameter(cmd, "@client_id", DbType.Int32, clientId);
                dbSvc.AddInParameter(cmd, "@location_id", DbType.Int32, locationId);
                dbSvc.AddInParameter(cmd, "@department_id", DbType.Int32, departmentId);
                dbSvc.AddInParameter(cmd, "@department_name", DbType.String, departmentName);
                dbSvc.AddInParameter(cmd, "@shift_desc", DbType.String, shiftDesc);
                dbSvc.AddInParameter(cmd, "@shift_type", DbType.Int32, shiftType);
                dbSvc.AddInParameter(cmd, "@shift_start_time", DbType.String, start);
                dbSvc.AddInParameter(cmd, "@shift_end_time", DbType.String, end);
                dbSvc.AddInParameter(cmd, "@shift_break_hours", DbType.Decimal, breakHours);
                dbSvc.AddInParameter(cmd, "@tracking_start_time", DbType.String, trackingStart);
                dbSvc.AddInParameter(cmd, "@tracking_end_time", DbType.String, trackingEnd);
                dbSvc.AddInParameter(cmd, "@tracking_multi_day", DbType.Boolean, multiDay);
                dbSvc.AddOutParameter(cmd, "@new_department_id", DbType.Int32, 4);
                dbSvc.AddOutParameter(cmd, "@new_shift_id", DbType.Int32, 4);

                int code = ExecuteForReturnCode(dbSvc, cmd);
                object dept = dbSvc.GetParameterValue(cmd, "@new_department_id");
                object shift = dbSvc.GetParameterValue(cmd, "@new_shift_id");
                newIds[0] = dept == null || dept == DBNull.Value ? 0 : Convert.ToInt32(dept);
                newIds[1] = shift == null || shift == DBNull.Value ? 0 : Convert.ToInt32(shift);
                return code;
            }
        }

        public int UpdateShift(int clientId, int shiftId, string shiftDesc, string start, string end, decimal breakHours,
            string trackingStart, string trackingEnd, bool multiDay, bool isVoid)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_ClientSetup_UpdateShift"))
            {
                dbSvc.AddInParameter(cmd, "@client_id", DbType.Int32, clientId);
                dbSvc.AddInParameter(cmd, "@shift_id", DbType.Int32, shiftId);
                dbSvc.AddInParameter(cmd, "@shift_desc", DbType.String, shiftDesc);
                dbSvc.AddInParameter(cmd, "@shift_start_time", DbType.String, start);
                dbSvc.AddInParameter(cmd, "@shift_end_time", DbType.String, end);
                dbSvc.AddInParameter(cmd, "@shift_break_hours", DbType.Decimal, breakHours);
                dbSvc.AddInParameter(cmd, "@tracking_start_time", DbType.String, trackingStart);
                dbSvc.AddInParameter(cmd, "@tracking_end_time", DbType.String, trackingEnd);
                dbSvc.AddInParameter(cmd, "@tracking_multi_day", DbType.Boolean, multiDay);
                dbSvc.AddInParameter(cmd, "@void", DbType.Boolean, isVoid);
                return ExecuteForReturnCode(dbSvc, cmd);
            }
        }

        // ------------------------------------------------------------------ stage 4: starting pay rate and job code

        /// <summary>
        /// One row per shift: what default pay rate and job code are in effect today, and how many rows exist at all.
        /// pay_now / job_now are NULL when no row's dates contain today.
        /// </summary>
        public DataTable GetShiftPayAndJobCodes(int clientId)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetSqlStringCommand(
                "SELECT csl.shift_id, ISNULL(d.department_name, '') AS department_name, ISNULL(s.shift_desc, '') AS shift_desc, " +
                "  (SELECT TOP 1 p.pay_rate FROM client_pay p WHERE p.client_id = csl.client_id AND p.location_id = csl.location_id " +
                "      AND p.shift_id = csl.shift_id AND @today BETWEEN p.effective_dt AND p.expiration_dt ORDER BY p.effective_dt DESC) AS pay_now, " +
                "  (SELECT COUNT(*) FROM client_pay p WHERE p.client_id = csl.client_id AND p.location_id = csl.location_id AND p.shift_id = csl.shift_id) AS pay_rows, " +
                "  (SELECT TOP 1 j.job_code FROM client_jobcode j WHERE j.client_id = csl.client_id AND j.location_id = csl.location_id " +
                "      AND j.shift_id = csl.shift_id AND @today BETWEEN j.effective_dt AND j.expiration_dt ORDER BY j.effective_dt DESC) AS job_now, " +
                "  (SELECT COUNT(*) FROM client_jobcode j WHERE j.client_id = csl.client_id AND j.location_id = csl.location_id AND j.shift_id = csl.shift_id) AS job_rows " +
                "FROM client_shift_location csl " +
                "LEFT JOIN shift s ON s.shift_id = csl.shift_id " +
                "LEFT JOIN department d ON d.department_id = csl.department_id " +
                "WHERE csl.client_id = @clientId " +
                "ORDER BY d.department_name, s.shift_type, csl.shift_id"))
            {
                dbSvc.AddInParameter(cmd, "@clientId", DbType.Int32, clientId);
                dbSvc.AddInParameter(cmd, "@today", DbType.DateTime, DateTime.Today);
                return dbSvc.ExecuteDataSet(cmd).Tables[0];
            }
        }

        public int AddInitialPayRate(int clientId, int shiftId, decimal payRate, DateTime effective, string createdBy)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_ClientSetup_AddInitialPayRate"))
            {
                dbSvc.AddInParameter(cmd, "@client_id", DbType.Int32, clientId);
                dbSvc.AddInParameter(cmd, "@shift_id", DbType.Int32, shiftId);
                dbSvc.AddInParameter(cmd, "@pay_rate", DbType.Currency, payRate);
                dbSvc.AddInParameter(cmd, "@effective_dt", DbType.DateTime, effective);
                dbSvc.AddInParameter(cmd, "@created_by", DbType.String, createdBy);
                return ExecuteForReturnCode(dbSvc, cmd);
            }
        }

        public int AddInitialJobCode(int clientId, int shiftId, string jobCode, DateTime effective, string createdBy)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_ClientSetup_AddInitialJobCode"))
            {
                dbSvc.AddInParameter(cmd, "@client_id", DbType.Int32, clientId);
                dbSvc.AddInParameter(cmd, "@shift_id", DbType.Int32, shiftId);
                dbSvc.AddInParameter(cmd, "@job_code", DbType.String, jobCode);
                dbSvc.AddInParameter(cmd, "@effective_dt", DbType.DateTime, effective);
                dbSvc.AddInParameter(cmd, "@created_by", DbType.String, createdBy);
                return ExecuteForReturnCode(dbSvc, cmd);
            }
        }

        private static int ExecuteForReturnCode(Database dbSvc, DbCommand cmd)
        {
            cmd.CommandTimeout = 60;
            DbParameter returnValue = cmd.CreateParameter();
            returnValue.ParameterName = "@RETURN_VALUE";
            returnValue.DbType = DbType.Int32;
            returnValue.Direction = ParameterDirection.ReturnValue;
            cmd.Parameters.Add(returnValue);

            dbSvc.ExecuteNonQuery(cmd);
            return returnValue.Value == null || returnValue.Value == DBNull.Value ? -1 : Convert.ToInt32(returnValue.Value);
        }
    }
}
