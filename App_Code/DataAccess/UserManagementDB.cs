using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using Microsoft.Practices.EnterpriseLibrary.Data;
using MSI.Web.MSINet.BusinessEntities;

namespace MSI.Web.MSINet.DataAccess
{
    public class UserManagementDB
    {
        private DataAccessHelper _dbHelper = new DataAccessHelper();

        #region User Operations

        public List<UserManagementInfo> GetAllUsers()
        {
            List<UserManagementInfo> users = new List<UserManagementInfo>();
            Database dbSvc = DatabaseFactory.CreateDatabase();
            DbCommand cmd = dbSvc.GetStoredProcCommand("aspnet_Membership_GetAllUsers");
            cmd.CommandTimeout = 120; // 2 minutes
            dbSvc.AddInParameter(cmd, "@ApplicationName", DbType.String, "ETicket");
            dbSvc.AddInParameter(cmd, "@PageIndex", DbType.Int32, 0);
            dbSvc.AddInParameter(cmd, "@PageSize", DbType.Int32, 5000); // Adjust as needed

            try
            {
                IDataReader dr = dbSvc.ExecuteReader(cmd);
                try
                {
                    while (dr.Read())
                    {
                        UserManagementInfo user = new UserManagementInfo
                        {
                            UserName = dr.GetString(dr.GetOrdinal("UserName")),
                            Email = dr.IsDBNull(dr.GetOrdinal("Email")) ? "" : dr.GetString(dr.GetOrdinal("Email")),   // logins can have no email
                            IsApproved = dr.GetBoolean(dr.GetOrdinal("IsApproved")),
                            IsLockedOut = dr.GetBoolean(dr.GetOrdinal("IsLockedOut")),
                            CreateDate = dr.GetDateTime(dr.GetOrdinal("CreateDate")),
                            LastLoginDate = dr.GetDateTime(dr.GetOrdinal("LastLoginDate")),
                            LastActivityDate = dr.GetDateTime(dr.GetOrdinal("LastActivityDate")),
                            UserId = dr.GetGuid(dr.GetOrdinal("UserId"))
                        };
                        users.Add(user);
                    }
                }
                catch (Exception drEx)
                {
                    throw drEx;
                }
                finally
                {
                    if (dr != null && !dr.IsClosed)
                        dr.Close();
                    dr.Dispose();
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
            finally
            {
                cmd.Dispose();
            }

            return users;
        }

        public UserManagementInfo GetUserByName(string username)
        {
            UserManagementInfo user = null;
            Database dbSvc = DatabaseFactory.CreateDatabase();
            DbCommand cmd = dbSvc.GetStoredProcCommand("aspnet_Membership_GetUserByName");
            cmd.CommandTimeout = 120; // 2 minutes
            dbSvc.AddInParameter(cmd, "@ApplicationName", DbType.String, "ETicket");
            dbSvc.AddInParameter(cmd, "@UserName", DbType.String, username);
            dbSvc.AddInParameter(cmd, "@CurrentTimeUtc", DbType.DateTime, DateTime.UtcNow);
            dbSvc.AddInParameter(cmd, "@UpdateLastActivity", DbType.Boolean, false);

            try
            {
                IDataReader dr = dbSvc.ExecuteReader(cmd);
                try
                {
                    if (dr.Read())
                    {
                        user = new UserManagementInfo
                        {
                            UserName = username,
                            Email = dr.IsDBNull(dr.GetOrdinal("Email")) ? "" : dr.GetString(dr.GetOrdinal("Email")),   // logins can have no email
                            IsApproved = dr.GetBoolean(dr.GetOrdinal("IsApproved")),
                            IsLockedOut = dr.GetBoolean(dr.GetOrdinal("IsLockedOut")),
                            CreateDate = dr.GetDateTime(dr.GetOrdinal("CreateDate")),
                            LastLoginDate = dr.GetDateTime(dr.GetOrdinal("LastLoginDate")),
                            LastActivityDate = dr.GetDateTime(dr.GetOrdinal("LastActivityDate")),
                            UserId = dr.GetGuid(dr.GetOrdinal("UserId"))
                        };
                    }
                }
                catch (Exception drEx)
                {
                    throw drEx;
                }
                finally
                {
                    if (dr != null && !dr.IsClosed)
                        dr.Close();
                    dr.Dispose();
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
            finally
            {
                cmd.Dispose();
            }

            return user;
        }

        public UserManagementInfo GetUserByEmail(string email)
        {
            UserManagementInfo user = null;
            Database dbSvc = DatabaseFactory.CreateDatabase();
            DbCommand cmd = dbSvc.GetStoredProcCommand("aspnet_Membership_GetUserByEmail");
            cmd.CommandTimeout = 120; // 2 minutes
            dbSvc.AddInParameter(cmd, "@ApplicationName", DbType.String, "ETicket");
            dbSvc.AddInParameter(cmd, "@Email", DbType.String, email);

            try
            {
                IDataReader dr = dbSvc.ExecuteReader(cmd);
                try
                {
                    if (dr.Read())
                    {
                        user = new UserManagementInfo
                        {
                            UserName = dr.GetString(dr.GetOrdinal("UserName")),
                            Email = email,
                            IsApproved = dr.GetBoolean(dr.GetOrdinal("IsApproved")),
                            IsLockedOut = dr.GetBoolean(dr.GetOrdinal("IsLockedOut")),
                            CreateDate = dr.GetDateTime(dr.GetOrdinal("CreateDate")),
                            LastLoginDate = dr.GetDateTime(dr.GetOrdinal("LastLoginDate")),
                            LastActivityDate = dr.GetDateTime(dr.GetOrdinal("LastActivityDate")),
                            UserId = dr.GetGuid(dr.GetOrdinal("UserId"))
                        };
                    }
                }
                catch (Exception drEx)
                {
                    throw drEx;
                }
                finally
                {
                    if (dr != null && !dr.IsClosed)
                        dr.Close();
                    dr.Dispose();
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
            finally
            {
                cmd.Dispose();
            }

            return user;
        }

        public UserManagementInfo GetUserById(string userId)
        {
            UserManagementInfo user = null;
            Database dbSvc = DatabaseFactory.CreateDatabase();
            DbCommand cmd = dbSvc.GetStoredProcCommand("aspnet_Membership_GetUserByUserId");
            cmd.CommandTimeout = 120; // 2 minutes
            dbSvc.AddInParameter(cmd, "@UserId", DbType.Guid, new Guid(userId));
            dbSvc.AddInParameter(cmd, "@CurrentTimeUtc", DbType.DateTime, DateTime.UtcNow);
            dbSvc.AddInParameter(cmd, "@UpdateLastActivity", DbType.Boolean, false);

            try
            {
                IDataReader dr = dbSvc.ExecuteReader(cmd);
                try
                {
                    if (dr.Read())
                    {
                        user = new UserManagementInfo
                        {
                            UserName = dr.GetString(dr.GetOrdinal("UserName")),
                            Email = dr.IsDBNull(dr.GetOrdinal("Email")) ? "" : dr.GetString(dr.GetOrdinal("Email")),   // logins can have no email
                            IsApproved = dr.GetBoolean(dr.GetOrdinal("IsApproved")),
                            IsLockedOut = dr.GetBoolean(dr.GetOrdinal("IsLockedOut")),
                            CreateDate = dr.GetDateTime(dr.GetOrdinal("CreateDate")),
                            LastLoginDate = dr.GetDateTime(dr.GetOrdinal("LastLoginDate")),
                            LastActivityDate = dr.GetDateTime(dr.GetOrdinal("LastActivityDate")),
                            UserId = new Guid(userId)
                        };
                    }
                }
                catch (Exception drEx)
                {
                    throw drEx;
                }
                finally
                {
                    if (dr != null && !dr.IsClosed)
                        dr.Close();
                    dr.Dispose();
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
            finally
            {
                cmd.Dispose();
            }

            return user;
        }

        #endregion

        #region Client Membership Operations

        public List<ClientInfo> GetClientsByUser(string username)
        {
            List<ClientInfo> clients = new List<ClientInfo>();
            Database dbSvc = DatabaseFactory.CreateDatabase();
            DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_GetClientsByUserName");
            cmd.CommandTimeout = 120; // 2 minutes
            dbSvc.AddInParameter(cmd, "@userName", DbType.String, username);

            try
            {
                IDataReader dr = dbSvc.ExecuteReader(cmd);
                try
                {
                    // msinet_GetClientsByUserName does not return CanViewVoidedClients (it only
                    // computes it into a local). Read it only if a future version adds the column.
                    int voidedIdx = -1;
                    for (int c = 0; c < dr.FieldCount; c++)
                    {
                        if (string.Equals(dr.GetName(c), "CanViewVoidedClients", StringComparison.OrdinalIgnoreCase))
                        {
                            voidedIdx = c;
                            break;
                        }
                    }
                    while (dr.Read())
                    {
                        ClientInfo client = new ClientInfo
                        {
                            ClientId = dr.GetInt32(dr.GetOrdinal("client_id")),
                            ClientName = dr.GetString(dr.GetOrdinal("client_name")),
                            PreferredClient = dr.GetBoolean(dr.GetOrdinal("preferred_client")),
                            CanViewVoidedClients = voidedIdx >= 0 && !dr.IsDBNull(voidedIdx) && dr.GetBoolean(voidedIdx)
                        };
                        clients.Add(client);
                    }
                }
                catch (Exception drEx)
                {
                    throw drEx;
                }
                finally
                {
                    if (dr != null && !dr.IsClosed)
                        dr.Close();
                    dr.Dispose();
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
            finally
            {
                cmd.Dispose();
            }

            return clients;
        }

        public List<ClientInfo> GetActiveClients()
        {
            List<ClientInfo> clients = new List<ClientInfo>();
            Database dbSvc = DatabaseFactory.CreateDatabase();
            DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_GetActiveClients");
            cmd.CommandTimeout = 120; // 2 minutes

            try
            {
                IDataReader dr = dbSvc.ExecuteReader(cmd);
                try
                {
                    while (dr.Read())
                    {
                        ClientInfo client = new ClientInfo
                        {
                            ClientId = dr.GetInt32(dr.GetOrdinal("client_id")),
                            ClientName = dr.GetString(dr.GetOrdinal("client_name")),
                            PreferredClient = false,
                            CanViewVoidedClients = false
                        };
                        clients.Add(client);
                    }
                }
                catch (Exception drEx)
                {
                    throw drEx;
                }
                finally
                {
                    if (dr != null && !dr.IsClosed)
                        dr.Close();
                    dr.Dispose();
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
            finally
            {
                cmd.Dispose();
            }

            return clients;
        }

        public void RemoveUserFromClient(string username, int clientId)
{
    Database dbSvc = DatabaseFactory.CreateDatabase();
    DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_RemoveUserFromClient");
    cmd.CommandTimeout = 120; // 2 minutes

    dbSvc.AddInParameter(cmd, "@username", DbType.String, username);
    dbSvc.AddInParameter(cmd, "@clientId", DbType.Int32, clientId);

    try
    {
        dbSvc.ExecuteNonQuery(cmd);
    }
    finally
    {
        cmd.Dispose();
    }
}

        public void SetPreferredClient(string username, int clientId)
{
    Database dbSvc = DatabaseFactory.CreateDatabase();
    DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_SetPreferredClient");
    cmd.CommandTimeout = 120; // 2 minutes

    dbSvc.AddInParameter(cmd, "@username", DbType.String, username);
    dbSvc.AddInParameter(cmd, "@clientId", DbType.Int32, clientId);

    try
    {
        dbSvc.ExecuteNonQuery(cmd);
    }
    finally
    {
        cmd.Dispose();
    }
}

        #endregion

        #region Department Operations

        public List<UserDeptInfo> GetClientDepartments(int clientId)
        {
            List<UserDeptInfo> departments = new List<UserDeptInfo>();
            Database dbSvc = DatabaseFactory.CreateDatabase();
            DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_GetClientDepartments");
            cmd.CommandTimeout = 120; // 2 minutes
            dbSvc.AddInParameter(cmd, "@clientID", DbType.Int32, clientId);

            try
            {
                IDataReader dr = dbSvc.ExecuteReader(cmd);
                try
                {
                    while (dr.Read())
                    {
                        UserDeptInfo department = new UserDeptInfo
                        {
                            DepartmentId = dr.GetInt32(dr.GetOrdinal("department_id")),
                            DepartmentName = dr.GetString(dr.GetOrdinal("department_name")),
                            ClientId = clientId
                        };
                        departments.Add(department);
                    }
                }
                catch (Exception drEx)
                {
                    throw drEx;
                }
                finally
                {
                    if (dr != null && !dr.IsClosed)
                        dr.Close();
                    dr.Dispose();
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
            finally
            {
                cmd.Dispose();
            }

            return departments;
        }

        public List<UserDeptInfo> GetDepartmentsByUser(string username, int clientId)
        {
            List<UserDeptInfo> departments = new List<UserDeptInfo>();
            Database dbSvc = DatabaseFactory.CreateDatabase();
            DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_GetDepartmentsByUser");
            cmd.CommandTimeout = 120; // 2 minutes
            dbSvc.AddInParameter(cmd, "@userName", DbType.String, username);
            dbSvc.AddInParameter(cmd, "@clientId", DbType.Int32, clientId);

            try
            {
                IDataReader dr = dbSvc.ExecuteReader(cmd);
                try
                {
                    while (dr.Read())
                    {
                        UserDeptInfo department = new UserDeptInfo
                        {
                            DepartmentId = dr.GetInt32(dr.GetOrdinal("department_id")),
                            DepartmentName = dr.GetString(dr.GetOrdinal("department_name")),
                            ClientId = clientId
                        };
                        departments.Add(department);
                    }
                }
                catch (Exception drEx)
                {
                    throw drEx;
                }
                finally
                {
                    if (dr != null && !dr.IsClosed)
                        dr.Close();
                    dr.Dispose();
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
            finally
            {
                cmd.Dispose();
            }

            return departments;
        }

        public void AddUserToClient(string username, int clientId, bool preferredClient, bool canViewVoidedClients)
{
    Database dbSvc = DatabaseFactory.CreateDatabase();
    DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_AddUserToClient");
    cmd.CommandTimeout = 120; // 2 minutes

    dbSvc.AddInParameter(cmd, "@username", DbType.String, username);
    dbSvc.AddInParameter(cmd, "@clientId", DbType.Int32, clientId);
    dbSvc.AddInParameter(cmd, "@preferredClient", DbType.Boolean, preferredClient);
    dbSvc.AddInParameter(cmd, "@canViewVoidedClients", DbType.Boolean, canViewVoidedClients);

    try
    {
        dbSvc.ExecuteNonQuery(cmd);
    }
    finally
    {
        cmd.Dispose();
    }
}

        // Reads a stored procedure's RETURN value after ExecuteNonQuery.
        private static int GetReturnValue(Database dbSvc, DbCommand cmd)
        {
            object v = dbSvc.GetParameterValue(cmd, "@RETURN_VALUE");
            return (v == null || v == DBNull.Value) ? 0 : Convert.ToInt32(v);
        }

        private static void AddReturnValue(Database dbSvc, DbCommand cmd)
        {
            dbSvc.AddParameter(cmd, "@RETURN_VALUE", DbType.Int32, ParameterDirection.ReturnValue,
                null, DataRowVersion.Default, null);
        }

        public void AddUserToDepartment(string username, int clientId, int departmentId, Guid? overrideRoleId)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_AddUserToDepartment");
            cmd.CommandTimeout = 120; // 2 minutes

            dbSvc.AddInParameter(cmd, "@username", DbType.String, username);
            dbSvc.AddInParameter(cmd, "@clientId", DbType.Int32, clientId);
            dbSvc.AddInParameter(cmd, "@departmentId", DbType.Int32, departmentId);
            dbSvc.AddInParameter(cmd, "@overrideRoleId", DbType.Guid,
                overrideRoleId.HasValue ? (object)overrideRoleId.Value : DBNull.Value);
            AddReturnValue(dbSvc, cmd);

            try
            {
                dbSvc.ExecuteNonQuery(cmd);
                // msinet_AddUserToDepartment reports problems via RETURN codes, not errors.
                switch (GetReturnValue(dbSvc, cmd))
                {
                    case 0: return;
                    case 1: throw new Exception("User '" + username + "' was not found.");
                    case 2: throw new Exception("Client #" + clientId + " was not found.");
                    case 3: throw new Exception("Department #" + departmentId + " was not found.");
                    case 4: throw new Exception("Department #" + departmentId + " does not belong to client #" + clientId + ".");
                    case 5: throw new Exception("User already has access to that department.");
                    default: throw new Exception("Unexpected result from msinet_AddUserToDepartment.");
                }
            }
            finally
            {
                cmd.Dispose();
            }
        }

        public void RemoveUserFromDepartment(string username, int clientId, int departmentId)
        {
            // Single proc, symmetric to msinet_AddUserToDepartment (see DepartmentManagementProcs.sql).
            Database dbSvc = DatabaseFactory.CreateDatabase();
            DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_RemoveUserFromDepartment");
            cmd.CommandTimeout = 120; // 2 minutes

            dbSvc.AddInParameter(cmd, "@username", DbType.String, username);
            dbSvc.AddInParameter(cmd, "@clientId", DbType.Int32, clientId);
            dbSvc.AddInParameter(cmd, "@departmentId", DbType.Int32, departmentId);
            AddReturnValue(dbSvc, cmd);

            try
            {
                dbSvc.ExecuteNonQuery(cmd);
                switch (GetReturnValue(dbSvc, cmd))
                {
                    case 0: return;
                    case 1: throw new Exception("User '" + username + "' was not found.");
                    case 2: throw new Exception("User '" + username + "' has no access to client #" + clientId + ".");
                    case 3: throw new Exception("User is not assigned to department #" + departmentId + ".");
                    default: throw new Exception("Unexpected result from msinet_RemoveUserFromDepartment.");
                }
            }
            finally
            {
                cmd.Dispose();
            }
        }

        #endregion

        #region Department / Shift Creation

        public List<ClientLocationInfo> GetClientLocations(int clientId)
        {
            List<ClientLocationInfo> locations = new List<ClientLocationInfo>();
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_ClientLocations"))
            {
                cmd.CommandTimeout = 120;
                dbSvc.AddInParameter(cmd, "@clientID", DbType.Int32, clientId);
                using (IDataReader dr = dbSvc.ExecuteReader(cmd))
                {
                    while (dr.Read())
                    {
                        locations.Add(new ClientLocationInfo
                        {
                            LocationId = dr.GetInt32(dr.GetOrdinal("location_id")),
                            LocationName = dr.GetString(dr.GetOrdinal("location_name"))
                        });
                    }
                }
            }
            return locations;
        }

        public List<ShiftTypeInfo> GetShiftTypes()
        {
            List<ShiftTypeInfo> types = new List<ShiftTypeInfo>();
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetSqlStringCommand(
                "SELECT shift_type, MIN(shift_name) AS shift_name FROM dbo.shift_type GROUP BY shift_type ORDER BY shift_type"))
            {
                cmd.CommandTimeout = 120;
                using (IDataReader dr = dbSvc.ExecuteReader(cmd))
                {
                    while (dr.Read())
                    {
                        types.Add(new ShiftTypeInfo
                        {
                            ShiftType = dr.GetInt32(dr.GetOrdinal("shift_type")),
                            ShiftName = dr.GetString(dr.GetOrdinal("shift_name"))
                        });
                    }
                }
            }
            return types;
        }

        /// <summary>
        /// Creates a department + its shift via msinet_CreateDepartmentAndShift.
        /// Returns the new ids. Throws with a clear message on a validation return code.
        /// </summary>
        public void CreateDepartmentAndShift(int clientId, int locationId, string departmentName, string shiftDesc,
            int shiftType, string shiftStart, string shiftEnd, decimal breakHours, string trackingStart,
            string trackingEnd, bool trackingMultiDay, int billTypeId,
            out int newDepartmentId, out int newShiftId)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_CreateDepartmentAndShift"))
            {
                cmd.CommandTimeout = 120;
                dbSvc.AddInParameter(cmd, "@client_id", DbType.Int32, clientId);
                dbSvc.AddInParameter(cmd, "@location_id", DbType.Int32, locationId);
                dbSvc.AddInParameter(cmd, "@department_name", DbType.String, departmentName);
                dbSvc.AddInParameter(cmd, "@shift_desc", DbType.String, shiftDesc ?? "");
                dbSvc.AddInParameter(cmd, "@shift_type", DbType.Int32, shiftType);
                dbSvc.AddInParameter(cmd, "@shift_start_time", DbType.String, shiftStart ?? "");
                dbSvc.AddInParameter(cmd, "@shift_end_time", DbType.String, shiftEnd ?? "");
                dbSvc.AddInParameter(cmd, "@shift_break_hours", DbType.Decimal, breakHours);
                dbSvc.AddInParameter(cmd, "@tracking_start_time", DbType.String, trackingStart ?? "");
                dbSvc.AddInParameter(cmd, "@tracking_end_time", DbType.String, trackingEnd ?? "");
                dbSvc.AddInParameter(cmd, "@tracking_multi_day", DbType.Boolean, trackingMultiDay);
                dbSvc.AddInParameter(cmd, "@bill_type_id", DbType.Int32, billTypeId);
                dbSvc.AddOutParameter(cmd, "@new_department_id", DbType.Int32, 4);
                dbSvc.AddOutParameter(cmd, "@new_shift_id", DbType.Int32, 4);
                AddReturnValue(dbSvc, cmd);

                dbSvc.ExecuteNonQuery(cmd);

                switch (GetReturnValue(dbSvc, cmd))
                {
                    case 0: break;
                    case 1: throw new Exception("Client #" + clientId + " was not found.");
                    case 2: throw new Exception("Location #" + locationId + " does not belong to client #" + clientId + ".");
                    case 3: throw new Exception("Department name is required.");
                    case 4: throw new Exception("Shift type " + shiftType + " is not a known shift type.");
                    default: throw new Exception("Unexpected result from msinet_CreateDepartmentAndShift.");
                }

                object d = dbSvc.GetParameterValue(cmd, "@new_department_id");
                object s = dbSvc.GetParameterValue(cmd, "@new_shift_id");
                if (d == null || d == DBNull.Value || s == null || s == DBNull.Value)
                    throw new Exception("Department was not created (no id returned).");
                newDepartmentId = Convert.ToInt32(d);
                newShiftId = Convert.ToInt32(s);
            }
        }

        /// <summary>
        /// Inserts the first client_pay row for a new department (msinet_UpdateDepartmentPay, @clientPayID=0).
        /// The proc resolves location_id/shift_id from client_shift_location for the dept + shift type.
        /// </summary>
        public void SetNewDepartmentPayRate(int clientId, int departmentId, int shiftType, decimal payRate,
            DateTime effectiveDate, DateTime expirationDate, string userName)
        {
            Database dbSvc = DatabaseFactory.CreateDatabase();
            using (DbCommand cmd = dbSvc.GetStoredProcCommand("msinet_UpdateDepartmentPay"))
            {
                cmd.CommandTimeout = 120;
                dbSvc.AddInParameter(cmd, "@clientPayID", DbType.Int32, 0);   // 0 = insert first rate
                dbSvc.AddInParameter(cmd, "@clientID", DbType.Int32, clientId);
                dbSvc.AddInParameter(cmd, "@shiftType", DbType.Int32, shiftType);
                dbSvc.AddInParameter(cmd, "@departmentID", DbType.Int32, departmentId);
                dbSvc.AddInParameter(cmd, "@payRate", DbType.Currency, payRate);
                dbSvc.AddInParameter(cmd, "@effectiveDate", DbType.DateTime, effectiveDate);
                dbSvc.AddInParameter(cmd, "@expirationDate", DbType.DateTime, expirationDate);
                dbSvc.AddInParameter(cmd, "@userName", DbType.String, userName);
                dbSvc.AddOutParameter(cmd, "@newClientPayID", DbType.Int32, 4);
                dbSvc.ExecuteNonQuery(cmd);
            }
        }

        #endregion
    }
}