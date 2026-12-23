/*
    SG360 daily client-roster export — split stored procedures.

    Replaces the single msinet_GetSG360ClientRoster (which logged transmission
    at query time, so a failed FTP would permanently mark records as "sent").

    New design:
      1) msinet_GetSG360ClientRoster_New  -> READS the not-yet-transmitted roster. NO logging.
      2) msinet_LogSG360Transmission      -> LOGS (marks transmitted). Called by the app
                                             ONLY AFTER the FTP upload succeeds.

    App flow (daily ~5 AM):
      call #1 (reader) -> if 0 rows, stop (nothing to send)
                       -> build CSV "MSI yyyy-MM-dd-HH-mm-ss.csv" and FTP it
                       -> on FTP success, call #2 (logger)

    NOTE (accuracy caveat): the logger re-derives the same "new" set as the reader.
    Between the two calls the roster is effectively static (single-client 5 AM batch),
    so the logged set == the sent set. If you ever need this to be bullet-proof against
    a roster edit in that window, switch the logger to accept the exact AgencyIDs sent.

    Run this whole script once on the MarketStaffIndustrial database.
*/
USE [MarketStaffIndustrial]
GO

/* ---------- 1) READER: returns not-yet-transmitted roster, no logging ---------- */
IF OBJECT_ID('dbo.msinet_GetSG360ClientRoster_New', 'P') IS NOT NULL
    DROP PROCEDURE dbo.msinet_GetSG360ClientRoster_New;
GO
CREATE PROCEDURE [dbo].[msinet_GetSG360ClientRoster_New]
    @client_id   INT = 309,
    @report_date DATETIME
AS
BEGIN
    SET NOCOUNT ON;

    SELECT
        e.aident_number                                              AS AgencyID,
        ISNULL(CAST(sg.sg360_id AS VARCHAR(50)), 'M' + e.aident_number) AS SG360ID,
        e.last_name                                                  AS LastName,
        e.first_name                                                 AS FirstName,
        'A'                                                          AS Status
    FROM
        client_roster cr
        JOIN employee e            ON cr.employee_id = e.employee_id
        LEFT JOIN sg360_employee_id sg ON e.employee_id = sg.employee_id
    WHERE
        cr.client_id = @client_id
        AND cr.effective_dt  <= DATEADD(day, 1, @report_date)
        AND cr.expiration_dt >= DATEADD(day, 1, @report_date)
        AND (cr.deleted = 0 OR cr.deleted IS NULL)
        AND NOT EXISTS (
            SELECT 1
            FROM sg360_transmission_log t
            WHERE t.AgencyID = e.aident_number
              AND t.SG360ID  = ISNULL(CAST(sg.sg360_id AS VARCHAR(50)), 'M' + e.aident_number)
        )
    ORDER BY
        e.last_name, e.first_name;
END
GO

/* ---------- 2) LOGGER: marks the new set transmitted (call AFTER FTP succeeds) ---------- */
IF OBJECT_ID('dbo.msinet_LogSG360Transmission', 'P') IS NOT NULL
    DROP PROCEDURE dbo.msinet_LogSG360Transmission;
GO
CREATE PROCEDURE [dbo].[msinet_LogSG360Transmission]
    @client_id   INT = 309,
    @report_date DATETIME
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO sg360_transmission_log (AgencyID, SG360ID, LastName, FirstName, TransmitDate)
    SELECT
        e.aident_number,
        ISNULL(CAST(sg.sg360_id AS VARCHAR(50)), 'M' + e.aident_number),
        e.last_name,
        e.first_name,
        GETDATE()
    FROM
        client_roster cr
        JOIN employee e            ON cr.employee_id = e.employee_id
        LEFT JOIN sg360_employee_id sg ON e.employee_id = sg.employee_id
    WHERE
        cr.client_id = @client_id
        AND cr.effective_dt  <= DATEADD(day, 1, @report_date)
        AND cr.expiration_dt >= DATEADD(day, 1, @report_date)
        AND (cr.deleted = 0 OR cr.deleted IS NULL)
        AND NOT EXISTS (
            SELECT 1
            FROM sg360_transmission_log t
            WHERE t.AgencyID = e.aident_number
              AND t.SG360ID  = ISNULL(CAST(sg.sg360_id AS VARCHAR(50)), 'M' + e.aident_number)
        );

    SELECT @@ROWCOUNT AS LoggedCount;
END
GO
