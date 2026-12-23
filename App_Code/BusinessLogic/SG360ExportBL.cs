using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Common;
using System.IO;
using System.Text;
using Microsoft.Practices.EnterpriseLibrary.Data;
using Renci.SshNet;

namespace MSI.Web.MSINet.BusinessLogic
{
    /// <summary>
    /// Daily SG360 client-roster export.
    ///   1) Read not-yet-transmitted roster  (SP: msinet_GetSG360ClientRoster_New)
    ///   2) Build CSV  "MSI yyyy-MM-dd-HH-mm-ss.csv"
    ///   3) SFTP it to SG360
    ///   4) ONLY after a successful upload, mark those records transmitted
    ///      (SP: msinet_LogSG360Transmission)
    /// If step 1 returns no rows, nothing is sent. If the SFTP upload throws,
    /// the logger is NOT called, so nothing is marked sent — it will retry next run.
    ///
    /// Triggered by /SG360Export.ashx, which Windows Task Scheduler hits at ~5 AM.
    /// Config (Web.config appSettings): Sg360ClientId, Sg360SftpHost, Sg360SftpPort,
    /// Sg360SftpUser, Sg360SftpPassword, Sg360SftpRemoteDir.
    /// Requires the SSH.NET NuGet package (Renci.SshNet).
    /// </summary>
    public class SG360ExportBL
    {
        private static readonly log4net.ILog log = log4net.LogManager.GetLogger(typeof(SG360ExportBL));

        public string Run()
        {
            int clientId;
            if (!int.TryParse(Cfg("Sg360ClientId", "309"), out clientId)) clientId = 309;
            DateTime reportDate = DateTime.Today; // today's date at run time
            string step = "1 of 3: read roster (msinet_GetSG360ClientRoster_New)";
            bool uploaded = false;
            try
            {

            Database db = DatabaseFactory.CreateDatabase();

            // 1) Read the not-yet-transmitted roster. No logging happens here.
            List<string> lines = new List<string>();
            lines.Add("AgencyID,SG360ID,LastName,FirstName,Status");
            int rowCount = 0;

            DbCommand read = db.GetStoredProcCommand("msinet_GetSG360ClientRoster_New");
            read.CommandTimeout = 120;
            db.AddInParameter(read, "@client_id", DbType.Int32, clientId);
            db.AddInParameter(read, "@report_date", DbType.DateTime, reportDate);

            using (IDataReader dr = db.ExecuteReader(read))
            {
                while (dr.Read())
                {
                    lines.Add(
                        Field(dr, "AgencyID") + "," +
                        Field(dr, "SG360ID") + "," +
                        Field(dr, "LastName") + "," +
                        Field(dr, "FirstName") + "," +
                        Field(dr, "Status"));
                    rowCount++;
                }
            }

            if (rowCount == 0)
            {
                log.Info("SG360 export: no new records; nothing sent.");
                return "No new records; nothing sent.";
            }

            step = "2 of 3: SFTP upload";
            // 2) Build the CSV (match existing format: comma-joined, no quoting, CRLF, UTF-8 no BOM).
            string fileName = "MSI " + DateTime.Now.ToString("yyyy-MM-dd-HH-mm-ss") + ".csv";
            byte[] content = new UTF8Encoding(false).GetBytes(string.Join("\r\n", lines.ToArray()) + "\r\n");

            // 3) SFTP upload. If this throws, the logger below is never reached.
            string host = Cfg("Sg360SftpHost", "sftp.sg360.com");
            int port; if (!int.TryParse(Cfg("Sg360SftpPort", "22"), out port)) port = 22;
            string user = Cfg("Sg360SftpUser");
            string pass = Cfg("Sg360SftpPassword");
            string remoteDir = Cfg("Sg360SftpRemoteDir", ".");
            string remotePath = (remoteDir.EndsWith("/") ? remoteDir : remoteDir + "/") + fileName;

            using (SftpClient sftp = new SftpClient(host, port, user, pass))
            {
                sftp.Connect();
                using (MemoryStream ms = new MemoryStream(content))
                {
                    sftp.UploadFile(ms, remotePath, true);
                }
                sftp.Disconnect();
            }

            uploaded = true;
            step = "3 of 3: mark as transmitted (msinet_LogSG360Transmission)";
            // 4) Upload succeeded -> mark these records transmitted.
            DbCommand logCmd = db.GetStoredProcCommand("msinet_LogSG360Transmission");
            logCmd.CommandTimeout = 120;
            db.AddInParameter(logCmd, "@client_id", DbType.Int32, clientId);
            db.AddInParameter(logCmd, "@report_date", DbType.DateTime, reportDate);
            db.ExecuteNonQuery(logCmd);

            string msg = "SG360 export: uploaded '" + fileName + "' (" + rowCount + " records) and logged transmission.";
            log.Info(msg);
            return msg;
            }
            catch (Exception ex)
            {
                // Say which step failed and whether the file had already gone, so the caller knows if a re-run would send duplicates.
                string detail = "step " + step + " failed (" + ex.GetType().Name + "): " + ex.Message
                    + (uploaded ? " THE FILE WAS ALREADY UPLOADED but the records were NOT marked as sent; a re-run will send them again."
                                : " Nothing was uploaded and nothing was marked as sent.");
                log.Error("SG360 export: " + detail, ex);
                throw new Exception(detail, ex);
            }
        }

        private static string Field(IDataReader dr, string name)
        {
            int i = dr.GetOrdinal(name);
            return dr.IsDBNull(i) ? "" : Convert.ToString(dr.GetValue(i));
        }

        private static string Cfg(string key, string fallback = null)
        {
            string v = ConfigurationManager.AppSettings[key];
            return string.IsNullOrEmpty(v) ? fallback : v;
        }
    }
}
