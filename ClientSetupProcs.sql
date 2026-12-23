/* =============================================================================
   Client setup procs for the Create/Modify Clients page (auth/ClientInfo.aspx).
   Run once against MarketStaffIndustrial. Safe to re-run (CREATE OR ALTER).

   Stage 1 of the client setup page: client record + primary location.

   Design rules for everything in this file:
     - No explicit transactions and no ROLLBACK. Each proc is one or two short
       single-row statements. If a later statement fails, the earlier one stays
       and the page shows what is still missing, so the step can simply be re-run.
     - Nothing is ever deleted. A client is switched off with is_active / void.
     - Existing procedures and tables are not altered.
   ============================================================================= */

USE [MarketStaffIndustrial]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

/* -----------------------------------------------------------------------------
   msinet_ClientSetup_CreateClient
   Creates a client by COPYING every setting from an existing "template" client
   (the same thing as copying a row by hand), with a new id, name and badge prefix.
   Also gives the creating login access to the new client so it shows in their list.

   The client id is supplied by the caller, because ids are not strictly sequential
   in this database. The page suggests the next free number.

   RETURN 0 ok | 1 name blank | 2 template client not found
          | 3 a client with that name already exists | 4 that client id is already used
          | 5 badge prefix must be one letter
   ----------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE [dbo].[msinet_ClientSetup_CreateClient]
    @client_id          int,
    @client_name        varchar(200),
    @emp_id_prefix      char(1),
    @template_client_id int,
    @created_by_user    nvarchar(256)
AS
BEGIN
    SET NOCOUNT ON;

    SET @client_name = LTRIM(RTRIM(ISNULL(@client_name, '')));
    IF @client_name = '' RETURN 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.client WHERE client_id = @template_client_id) RETURN 2;
    IF EXISTS (SELECT 1 FROM dbo.client WHERE client_name = @client_name) RETURN 3;
    IF @client_id IS NULL OR @client_id <= 0 OR EXISTS (SELECT 1 FROM dbo.client WHERE client_id = @client_id) RETURN 4;
    IF @emp_id_prefix IS NULL OR @emp_id_prefix NOT LIKE '[A-Za-z]' RETURN 5;

    INSERT INTO dbo.client
        (client_id, client_name, emp_id_prefix, add_office_cd_employee, ticket_number_prefix, ticket_number_length,
         work_ticket_template, has_temp_numbers, ticket_sort_order, week_start_day_idx, max_ticket_employees,
         has_roster_employees, maintains_employee_schedules, requires_lunch_in_out, calculate_summary_hours,
         general_department_id, week_start_idx, display_pay_rates, display_job_codes, display_submit_hours,
         display_invoice, approve_hours, display_schedule, enable_punch_reports, employee_history_exact_punch_times,
         ticket_tracking_exact_late_punches, display_weekly_reports_sunday_to_saturday, image_dir, display_bonuses,
         display_pay_rate_maintenance, display_weekly_reports_wednesday_to_tuesday, void, display_temps,
         display_start_date, display_break_times, use_exact_times, roster_based_pay_rates,
         show_locations_hours_report, display_weekly_reports_saturday_to_friday, exact_punch_in_out,
         display_weekly_reports_friday_to_thursday, is_active)
    SELECT
         @client_id, @client_name, UPPER(@emp_id_prefix), t.add_office_cd_employee, t.ticket_number_prefix, t.ticket_number_length,
         t.work_ticket_template, t.has_temp_numbers, t.ticket_sort_order, t.week_start_day_idx, t.max_ticket_employees,
         t.has_roster_employees, t.maintains_employee_schedules, t.requires_lunch_in_out, t.calculate_summary_hours,
         NULL, t.week_start_idx, t.display_pay_rates, t.display_job_codes, t.display_submit_hours,
         t.display_invoice, t.approve_hours, t.display_schedule, t.enable_punch_reports, t.employee_history_exact_punch_times,
         t.ticket_tracking_exact_late_punches, t.display_weekly_reports_sunday_to_saturday, CAST(@client_id AS varchar(20)), t.display_bonuses,
         t.display_pay_rate_maintenance, t.display_weekly_reports_wednesday_to_tuesday, 0, t.display_temps,
         t.display_start_date, t.display_break_times, t.use_exact_times, t.roster_based_pay_rates,
         t.show_locations_hours_report, t.display_weekly_reports_saturday_to_friday, t.exact_punch_in_out,
         t.display_weekly_reports_friday_to_thursday, 1
    FROM dbo.client t
    WHERE t.client_id = @template_client_id;

    -- Let the person who created it see it (WebTrax lists only clients a login has a membership for).
    INSERT INTO dbo.client_membership (UserId, client_id, preferred_client, CanViewVoidedClients)
    SELECT u.UserId, @client_id, 0, 0
    FROM dbo.aspnet_Users u
    WHERE u.LoweredUserName = LOWER(@created_by_user)
      AND NOT EXISTS (SELECT 1 FROM dbo.client_membership m WHERE m.UserId = u.UserId AND m.client_id = @client_id);

    RETURN 0;
END
GO

/* -----------------------------------------------------------------------------
   msinet_ClientSetup_UpdateClient
   Changes only the name, badge prefix and active flag of an existing client.
   RETURN 0 ok | 1 name blank | 2 client not found
          | 3 another client already has that name | 5 badge prefix must be one letter
   ----------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE [dbo].[msinet_ClientSetup_UpdateClient]
    @client_id     int,
    @client_name   varchar(200),
    @emp_id_prefix char(1),
    @is_active     bit
AS
BEGIN
    SET NOCOUNT ON;

    SET @client_name = LTRIM(RTRIM(ISNULL(@client_name, '')));
    IF @client_name = '' RETURN 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.client WHERE client_id = @client_id) RETURN 2;
    IF EXISTS (SELECT 1 FROM dbo.client WHERE client_name = @client_name AND client_id <> @client_id) RETURN 3;
    IF @emp_id_prefix IS NULL OR @emp_id_prefix NOT LIKE '[A-Za-z]' RETURN 5;

    UPDATE dbo.client
    SET client_name = @client_name, emp_id_prefix = UPPER(@emp_id_prefix), is_active = @is_active
    WHERE client_id = @client_id;

    RETURN 0;
END
GO

/* -----------------------------------------------------------------------------
   msinet_ClientSetup_SaveLocation
   Adds the location if the client does not have it yet, otherwise updates it.
   RETURN 0 ok | 1 location name blank | 2 client not found | 3 state must be 2 letters
   ----------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE [dbo].[msinet_ClientSetup_SaveLocation]
    @client_id     int,
    @location_id   int,
    @location_name varchar(150),
    @address_1     varchar(250),
    @address_2     varchar(250),
    @city          varchar(150),
    @state         char(2),
    @zip           varchar(5),
    @zip_4         varchar(4),
    @phone_area    varchar(3),
    @phone_prefix  varchar(3),
    @phone_last4   varchar(4)
AS
BEGIN
    SET NOCOUNT ON;

    SET @location_name = LTRIM(RTRIM(ISNULL(@location_name, '')));
    IF @location_name = '' RETURN 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.client WHERE client_id = @client_id) RETURN 2;
    IF @state IS NULL OR LEN(LTRIM(RTRIM(@state))) <> 2 RETURN 3;

    IF EXISTS (SELECT 1 FROM dbo.client_location WHERE client_id = @client_id AND location_id = @location_id)
        UPDATE dbo.client_location
        SET location_name = @location_name,
            location_address_1 = ISNULL(@address_1, ''), location_address_2 = ISNULL(@address_2, ''),
            location_city = ISNULL(@city, ''), location_state = UPPER(@state),
            location_zip = ISNULL(@zip, ''), location_zip_4 = ISNULL(@zip_4, ''),
            location_phone_area = ISNULL(@phone_area, ''), location_phone_prefix = ISNULL(@phone_prefix, ''),
            location_phone_last4 = ISNULL(@phone_last4, '')
        WHERE client_id = @client_id AND location_id = @location_id;
    ELSE
        INSERT INTO dbo.client_location
            (client_id, location_id, location_name, location_address_1, location_address_2, location_city,
             location_state, location_zip, location_zip_4, location_phone_area, location_phone_prefix, location_phone_last4)
        VALUES
            (@client_id, @location_id, @location_name, ISNULL(@address_1, ''), ISNULL(@address_2, ''), ISNULL(@city, ''),
             UPPER(@state), ISNULL(@zip, ''), ISNULL(@zip_4, ''), ISNULL(@phone_area, ''), ISNULL(@phone_prefix, ''), ISNULL(@phone_last4, ''));

    RETURN 0;
END
GO

/* =============================================================================
   Stage 2 of the client setup page: billing multiplier and per-employee overrides.
   (User access needs no new procedures; it uses msinet_AddUserToClient.)
   ============================================================================= */

/* -----------------------------------------------------------------------------
   msinet_ClientSetup_SaveMultiplier
   Sets the client's regular and overtime billing multipliers.
     - Client already has a multiplier row: only multiplier and ot_multiplier change.
       Dates and the other multiplier columns are left exactly as they are.
       (The older msinet_SetClientMultiplier resets effective_dt to "now" on every save.)
     - No row yet: one is added, effective from @effective_dt, open-ended, other multipliers 0.
   RETURN 0 ok | 1 client not found | 2 multipliers must be greater than zero
   ----------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE [dbo].[msinet_ClientSetup_SaveMultiplier]
    @client_id     int,
    @multiplier    decimal(10,4),
    @ot_multiplier decimal(10,4),
    @effective_dt  datetime
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.client WHERE client_id = @client_id) RETURN 1;
    IF @multiplier IS NULL OR @multiplier <= 0 OR @ot_multiplier IS NULL OR @ot_multiplier <= 0 RETURN 2;

    IF EXISTS (SELECT 1 FROM dbo.client_multiplier WHERE client_id = @client_id)
        UPDATE dbo.client_multiplier
        SET multiplier = @multiplier, ot_multiplier = @ot_multiplier
        WHERE client_id = @client_id;
    ELSE
        INSERT INTO dbo.client_multiplier
            (client_id, multiplier, ot_multiplier, effective_dt, expiration_dt,
             multiplier2, ot_multiplier2, bonus_multiplier, passThru_multiplier, other_multiplier, vacation_multiplier)
        VALUES
            (@client_id, @multiplier, @ot_multiplier, ISNULL(@effective_dt, CAST(GETDATE() AS date)), '9999-01-01',
             0, 0, 0, 0, 0, 0);

    RETURN 0;
END
GO

/* -----------------------------------------------------------------------------
   msinet_ClientSetup_AddMultiplierOverride
   Adds a per-employee multiplier (customer agreement) for one Aident number.
   RETURN 0 ok | 1 client not found | 2 no employee has that Aident number
          | 3 multipliers must be greater than zero
   ----------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE [dbo].[msinet_ClientSetup_AddMultiplierOverride]
    @client_id      int,
    @aident_number  varchar(12),
    @reg_multiplier decimal(10,4),
    @ot_multiplier  decimal(10,4),
    @effective_dt   datetime
AS
BEGIN
    SET NOCOUNT ON;

    SET @aident_number = LTRIM(RTRIM(ISNULL(@aident_number, '')));
    IF NOT EXISTS (SELECT 1 FROM dbo.client WHERE client_id = @client_id) RETURN 1;
    IF @aident_number = '' OR NOT EXISTS (SELECT 1 FROM dbo.employee WHERE aident_number = @aident_number) RETURN 2;
    IF @reg_multiplier IS NULL OR @reg_multiplier <= 0 OR @ot_multiplier IS NULL OR @ot_multiplier <= 0 RETURN 3;

    INSERT INTO dbo.client_multiplier_override (client_id, aident_number, reg_multiplier, ot_multiplier, effective_dt, void)
    VALUES (@client_id, @aident_number, @reg_multiplier, @ot_multiplier, ISNULL(@effective_dt, CAST(GETDATE() AS date)), 0);

    RETURN 0;
END
GO

/* -----------------------------------------------------------------------------
   msinet_ClientSetup_VoidMultiplierOverride
   Marks one override row void. The row is kept; nothing is deleted.
   RETURN 0 ok | 1 row not found for that client
   ----------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE [dbo].[msinet_ClientSetup_VoidMultiplierOverride]
    @client_id   int,
    @override_id int
AS
BEGIN
    SET NOCOUNT ON;

    IF NOT EXISTS (SELECT 1 FROM dbo.client_multiplier_override
                   WHERE client_multiplier_override_id = @override_id AND client_id = @client_id) RETURN 1;

    UPDATE dbo.client_multiplier_override SET void = 1
    WHERE client_multiplier_override_id = @override_id AND client_id = @client_id;

    RETURN 0;
END
GO

/* =============================================================================
   Stage 3 of the client setup page: departments and shifts.
   ============================================================================= */

/* -----------------------------------------------------------------------------
   msinet_ClientSetup_AddShift
   Adds one shift to a client and ties it to a department:
       [department]  (only when @department_id is 0: a new one is created)
       shift  ->  client_shift  ->  client_shift_location
   Works for both layouts in use: one department with several shifts (pass the
   existing department id for the 2nd and 3rd shift), or one department per shift.

   Column values follow how existing clients are set up by hand: shift_name on
   client_shift_location is the department name, bill_type_id 1, webtrax_sort 1.

   No transaction: four single-row inserts in dependency order. If one fails, the
   earlier rows stay. A department or shift row that is not yet linked to a client
   is invisible to WebTrax, so a half-finished add does no harm; just add again.

   RETURN 0 ok | 1 client not found | 2 location not found for client
          | 3 department name blank (new department) | 4 unknown shift type
          | 5 department id is not one this client already uses
          | 6 a time is not in HH:MM 24-hour form | 7 shift description blank
   ----------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE [dbo].[msinet_ClientSetup_AddShift]
    @client_id           int,
    @location_id         int,
    @department_id       int,            -- 0 = create a new department from @department_name
    @department_name     varchar(200),
    @shift_desc          varchar(100),
    @shift_type          int,
    @shift_start_time    varchar(5),
    @shift_end_time      varchar(5),
    @shift_break_hours   numeric(5,2),
    @tracking_start_time varchar(5),
    @tracking_end_time   varchar(5),
    @tracking_multi_day  bit,
    @new_department_id   int OUTPUT,
    @new_shift_id        int OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @new_department_id = NULL;
    SET @new_shift_id = NULL;

    DECLARE @time_pattern varchar(30) = '[0-2][0-9]:[0-5][0-9]';
    SET @department_name = LTRIM(RTRIM(ISNULL(@department_name, '')));
    SET @shift_desc      = LTRIM(RTRIM(ISNULL(@shift_desc, '')));
    SET @department_id   = ISNULL(@department_id, 0);

    IF NOT EXISTS (SELECT 1 FROM dbo.client WHERE client_id = @client_id) RETURN 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.client_location WHERE client_id = @client_id AND location_id = @location_id) RETURN 2;
    IF @department_id = 0 AND @department_name = '' RETURN 3;
    IF NOT EXISTS (SELECT 1 FROM dbo.shift_type WHERE shift_type = @shift_type) RETURN 4;
    IF @department_id <> 0 AND NOT EXISTS (SELECT 1 FROM dbo.client_shift_location
                                           WHERE client_id = @client_id AND department_id = @department_id) RETURN 5;
    IF @shift_start_time NOT LIKE @time_pattern OR @shift_end_time NOT LIKE @time_pattern
       OR @tracking_start_time NOT LIKE @time_pattern OR @tracking_end_time NOT LIKE @time_pattern
       OR LEFT(@shift_start_time, 2) > '23' OR LEFT(@shift_end_time, 2) > '23'
       OR LEFT(@tracking_start_time, 2) > '23' OR LEFT(@tracking_end_time, 2) > '23' RETURN 6;
    IF @shift_desc = '' RETURN 7;

    DECLARE @ids TABLE (id int);

    -- 1) department (new only). Next id = highest + 1; the lock stops two people taking the same number.
    IF @department_id = 0
    BEGIN
        INSERT INTO dbo.department (department_id, department_name)
        OUTPUT inserted.department_id INTO @ids
        SELECT (SELECT ISNULL(MAX(department_id), 0) + 1 FROM dbo.department WITH (UPDLOCK, HOLDLOCK)), @department_name;

        SELECT @department_id = id FROM @ids;
        DELETE FROM @ids;
    END
    ELSE
        SELECT @department_name = department_name FROM dbo.department WHERE department_id = @department_id;

    SET @new_department_id = @department_id;

    -- 2) shift
    INSERT INTO dbo.shift (shift_id, shift_desc, shift_type)
    OUTPUT inserted.shift_id INTO @ids
    SELECT (SELECT ISNULL(MAX(shift_id), 0) + 1 FROM dbo.shift WITH (UPDLOCK, HOLDLOCK)), @shift_desc, @shift_type;

    SELECT @new_shift_id = id FROM @ids;

    -- 3) client <-> shift
    INSERT INTO dbo.client_shift (client_id, shift_id, eticket_due_time)
    VALUES (@client_id, @new_shift_id, '');

    -- 4) client <-> shift <-> location <-> department
    INSERT INTO dbo.client_shift_location
        (client_id, shift_id, location_id, shift_name, shift_start_time, shift_end_time, shift_break_hours,
         ticket_due_time, supervisor_id, department_id, bill_type_id, email_address, alternate_start_time,
         tracking_start_time, tracking_end_time, tracking_multi_day, webtrax_sort, void)
    VALUES
        (@client_id, @new_shift_id, @location_id, @department_name, @shift_start_time, @shift_end_time, ISNULL(@shift_break_hours, 0),
         '', NULL, @department_id, 1, NULL, NULL,
         @tracking_start_time, @tracking_end_time, ISNULL(@tracking_multi_day, 0), 1, 0);

    RETURN 0;
END
GO

/* =============================================================================
   Stage 4 of the client setup page: STARTING default pay rate and job code per shift.

   Scope is deliberately narrow: these only add the FIRST row for a shift.
   Changing a rate later stays on the existing Maintain Pay Rates page, because a
   change has to close the old row at the right week boundary (the Hours Report
   picks the row whose dates contain the WEEK-ENDING date).
   ============================================================================= */

/* -----------------------------------------------------------------------------
   msinet_ClientSetup_AddInitialPayRate
   RETURN 0 ok | 1 shift is not one of this client's | 2 pay rate must be greater than zero
          | 3 the shift already has a default pay rate row (change it on Maintain Pay Rates)
   ----------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE [dbo].[msinet_ClientSetup_AddInitialPayRate]
    @client_id    int,
    @shift_id     int,
    @pay_rate     money,
    @effective_dt datetime,
    @created_by   varchar(100)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @location_id int;
    SELECT TOP 1 @location_id = location_id FROM dbo.client_shift_location
    WHERE client_id = @client_id AND shift_id = @shift_id;

    IF @location_id IS NULL RETURN 1;
    IF @pay_rate IS NULL OR @pay_rate <= 0 RETURN 2;
    IF EXISTS (SELECT 1 FROM dbo.client_pay WHERE client_id = @client_id AND shift_id = @shift_id AND location_id = @location_id) RETURN 3;

    INSERT INTO dbo.client_pay (client_id, location_id, shift_id, pay_rate, effective_dt, expiration_dt, created_by, created_dt)
    VALUES (@client_id, @location_id, @shift_id, @pay_rate, ISNULL(@effective_dt, CAST(GETDATE() AS date)), '9999-12-01', @created_by, GETDATE());

    RETURN 0;
END
GO

/* -----------------------------------------------------------------------------
   msinet_ClientSetup_AddInitialJobCode
   RETURN 0 ok | 1 shift is not one of this client's | 2 job code blank
          | 3 the shift already has a job code row
   ----------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE [dbo].[msinet_ClientSetup_AddInitialJobCode]
    @client_id    int,
    @shift_id     int,
    @job_code     varchar(100),
    @effective_dt datetime,
    @created_by   varchar(100)
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @location_id int;
    SELECT TOP 1 @location_id = location_id FROM dbo.client_shift_location
    WHERE client_id = @client_id AND shift_id = @shift_id;

    SET @job_code = LTRIM(RTRIM(ISNULL(@job_code, '')));
    IF @location_id IS NULL RETURN 1;
    IF @job_code = '' RETURN 2;
    IF EXISTS (SELECT 1 FROM dbo.client_jobcode WHERE client_id = @client_id AND shift_id = @shift_id AND location_id = @location_id) RETURN 3;

    INSERT INTO dbo.client_jobcode (client_id, location_id, shift_id, job_code, effective_dt, expiration_dt, created_by, created_dt)
    VALUES (@client_id, @location_id, @shift_id, @job_code, ISNULL(@effective_dt, CAST(GETDATE() AS date)), '9999-01-01', @created_by, GETDATE());

    RETURN 0;
END
GO

/* =============================================================================
   Stage 5 of the client setup page: change or void an existing shift.
   ============================================================================= */

/* -----------------------------------------------------------------------------
   msinet_ClientSetup_UpdateShift
   Changes a shift's description, times, break, tracking window and void flag.
   It does NOT change the shift number, the department, or any roster: people already
   rostered keep the break recorded on their own roster row.
   Two single-row updates, no transaction.

   RETURN 0 ok | 1 shift is not one of this client's
          | 6 a time is not in HH:MM 24-hour form | 7 shift description blank
   ----------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE [dbo].[msinet_ClientSetup_UpdateShift]
    @client_id           int,
    @shift_id            int,
    @shift_desc          varchar(100),
    @shift_start_time    varchar(5),
    @shift_end_time      varchar(5),
    @shift_break_hours   numeric(5,2),
    @tracking_start_time varchar(5),
    @tracking_end_time   varchar(5),
    @tracking_multi_day  bit,
    @void                bit
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @time_pattern varchar(30) = '[0-2][0-9]:[0-5][0-9]';
    SET @shift_desc = LTRIM(RTRIM(ISNULL(@shift_desc, '')));

    IF NOT EXISTS (SELECT 1 FROM dbo.client_shift_location WHERE client_id = @client_id AND shift_id = @shift_id) RETURN 1;
    IF @shift_start_time NOT LIKE @time_pattern OR @shift_end_time NOT LIKE @time_pattern
       OR @tracking_start_time NOT LIKE @time_pattern OR @tracking_end_time NOT LIKE @time_pattern
       OR LEFT(@shift_start_time, 2) > '23' OR LEFT(@shift_end_time, 2) > '23'
       OR LEFT(@tracking_start_time, 2) > '23' OR LEFT(@tracking_end_time, 2) > '23' RETURN 6;
    IF @shift_desc = '' RETURN 7;

    UPDATE dbo.client_shift_location
    SET shift_start_time = @shift_start_time, shift_end_time = @shift_end_time,
        shift_break_hours = ISNULL(@shift_break_hours, 0),
        tracking_start_time = @tracking_start_time, tracking_end_time = @tracking_end_time,
        tracking_multi_day = ISNULL(@tracking_multi_day, 0), void = ISNULL(@void, 0)
    WHERE client_id = @client_id AND shift_id = @shift_id;

    UPDATE dbo.shift SET shift_desc = @shift_desc WHERE shift_id = @shift_id;

    RETURN 0;
END
GO
