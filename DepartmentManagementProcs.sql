/* =============================================================================
   Department management procs for the MSIWebTrax User Viewer integration.
   Run against MarketStaffIndustrial. Both are idempotent (CREATE OR ALTER).

   1. msinet_RemoveUserFromDepartment  — symmetric to msinet_AddUserToDepartment.
      Replaces the broken C# path that called a nonexistent proc.
   2. msinet_CreateDepartmentAndShift  — creates department + shift + client_shift
      + client_shift_location in one transaction with OUTPUT ids.
      (Does NOT alter the legacy AddNewShiftAndDepartment.)
   ============================================================================= */

USE [MarketStaffIndustrial]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

/* -----------------------------------------------------------------------------
   msinet_RemoveUserFromDepartment
   RETURN 0 ok | 1 user not found | 2 user has no membership for client
          | 3 user not assigned to that department
   ----------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE [dbo].[msinet_RemoveUserFromDepartment]
    @username     nvarchar(256),
    @clientId     int,
    @departmentId int
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @userId uniqueidentifier;
    SELECT @userId = UserId FROM dbo.aspnet_Users WHERE UserName = @username;
    IF @userId IS NULL RETURN 1;

    DECLARE @clientMembershipId int;
    SELECT @clientMembershipId = client_membership_id
    FROM   dbo.client_membership
    WHERE  UserId = @userId AND client_id = @clientId;
    IF @clientMembershipId IS NULL RETURN 2;

    IF NOT EXISTS (SELECT 1 FROM dbo.user_department
                   WHERE client_membership_id = @clientMembershipId AND department_id = @departmentId)
        RETURN 3;

    DELETE FROM dbo.user_department
    WHERE client_membership_id = @clientMembershipId AND department_id = @departmentId;

    RETURN 0;
END
GO

/* -----------------------------------------------------------------------------
   msinet_CreateDepartmentAndShift
   Creates ONE new department and ONE new shift for it at the given location
   (the existing one-shift-per-department convention), then links them via
   client_shift and client_shift_location.

   RETURN 0 ok | 1 client not found | 2 location not found for client
          | 3 department name blank | 4 unknown shift_type
   department_id / shift_id are non-IDENTITY: next id = MAX+1 taken under
   UPDLOCK,HOLDLOCK so concurrent creates cannot collide on a key.
   ----------------------------------------------------------------------------- */
CREATE OR ALTER PROCEDURE [dbo].[msinet_CreateDepartmentAndShift]
    @client_id            int,
    @location_id          int,
    @department_name      varchar(200),
    @shift_desc           varchar(100),
    @shift_type           int,
    @shift_start_time     varchar(50),
    @shift_end_time       varchar(50),
    @shift_break_hours    numeric(5,2),
    @tracking_start_time  varchar(50),
    @tracking_end_time    varchar(50),
    @tracking_multi_day   bit,
    @bill_type_id         int = 1,
    @new_department_id    int OUTPUT,
    @new_shift_id         int OUTPUT
AS
BEGIN
    SET NOCOUNT ON;
    SET @new_department_id = NULL;
    SET @new_shift_id      = NULL;

    -- validation ---------------------------------------------------------------
    IF NOT EXISTS (SELECT 1 FROM dbo.client WHERE client_id = @client_id)
        RETURN 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.client_location WHERE client_id = @client_id AND location_id = @location_id)
        RETURN 2;
    IF @department_name IS NULL OR LTRIM(RTRIM(@department_name)) = ''
        RETURN 3;
    IF NOT EXISTS (SELECT 1 FROM dbo.shift_type WHERE shift_type = @shift_type)
        RETURN 4;

    SET @department_name     = LTRIM(RTRIM(@department_name));
    SET @shift_desc          = ISNULL(LTRIM(RTRIM(@shift_desc)), '');
    SET @tracking_start_time = ISNULL(@tracking_start_time, '');
    SET @tracking_end_time   = ISNULL(@tracking_end_time, '');
    SET @bill_type_id        = ISNULL(@bill_type_id, 1);

    BEGIN TRY
        BEGIN TRANSACTION;

        -- next ids (locked so two admins can't pick the same number)
        SELECT @new_department_id = ISNULL(MAX(department_id), 0) + 1
        FROM dbo.department WITH (UPDLOCK, HOLDLOCK);

        SELECT @new_shift_id = ISNULL(MAX(shift_id), 0) + 1
        FROM dbo.shift WITH (UPDLOCK, HOLDLOCK);

        INSERT INTO dbo.department (department_id, department_name)
        VALUES (@new_department_id, @department_name);

        INSERT INTO dbo.shift (shift_id, shift_desc, shift_type)
        VALUES (@new_shift_id, @shift_desc, @shift_type);

        INSERT INTO dbo.client_shift (client_id, shift_id, eticket_due_time)
        VALUES (@client_id, @new_shift_id, '');

        INSERT INTO dbo.client_shift_location
            (client_id, shift_id, location_id, shift_name,
             shift_start_time, shift_end_time, shift_break_hours, ticket_due_time,
             department_id, bill_type_id,
             tracking_start_time, tracking_end_time, tracking_multi_day,
             webtrax_sort, void)
        VALUES
            (@client_id, @new_shift_id, @location_id, @shift_desc,
             @shift_start_time, @shift_end_time, @shift_break_hours, '',
             @new_department_id, @bill_type_id,
             @tracking_start_time, @tracking_end_time, @tracking_multi_day,
             1, 0);

        COMMIT TRANSACTION;
        RETURN 0;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        SET @new_department_id = NULL;
        SET @new_shift_id      = NULL;
        DECLARE @msg nvarchar(4000) = ERROR_MESSAGE(),
                @sev int            = ERROR_SEVERITY(),
                @st  int            = ERROR_STATE();
        RAISERROR (@msg, @sev, @st);
        RETURN -1;
    END CATCH
END
GO
