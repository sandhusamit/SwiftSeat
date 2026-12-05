SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;

SET NOCOUNT ON;
SET XACT_ABORT OFF;

BEGIN TRANSACTION;

BEGIN TRY

    DECLARE @UserId INT;
    DECLARE @VenueId INT;
    DECLARE @EventId INT;
    DECLARE @CategoryId INT;
    DECLARE @SeatId INT;
    DECLARE @BookingId INT;
    DECLARE @Suffix NVARCHAR(36) = CONVERT(NVARCHAR(36), NEWID());

    -- Create temporary valid records
    INSERT INTO Users
        (FullName, Email, PasswordHash, Role, IsActive, CreatedAtUtc)
    VALUES
        ('Validation User', CONCAT(@Suffix, '@example.com'),
         'TEST_ONLY', 'Organizer', 1, SYSUTCDATETIME());

    SET @UserId = SCOPE_IDENTITY();

    INSERT INTO Venues (Name, Address, City, Capacity)
    VALUES ('Validation Venue', '123 Test Street', 'Toronto', 100);

    SET @VenueId = SCOPE_IDENTITY();

    INSERT INTO Events
        (OrganizerId, VenueId, Title, Description, Category,
         StartAtUtc, EndAtUtc, Status)
    VALUES
        (@UserId, @VenueId, 'Validation Event', 'Test',
         'Community', DATEADD(DAY, 1, SYSUTCDATETIME()),
         DATEADD(DAY, 2, SYSUTCDATETIME()), 'Published');

    SET @EventId = SCOPE_IDENTITY();

    INSERT INTO TicketCategories (EventId, Name, Price)
    VALUES (@EventId, 'General', 25.00);

    SET @CategoryId = SCOPE_IDENTITY();

    INSERT INTO EventSeats (EventId, TicketCategoryId, SeatLabel)
    VALUES (@EventId, @CategoryId, 'A1');

    SET @SeatId = SCOPE_IDENTITY();

    INSERT INTO Bookings
        (UserId, EventId, TotalAmount, Status, CreatedAtUtc)
    VALUES
        (@UserId, @EventId, 25.00, 'Confirmed', SYSUTCDATETIME());

    SET @BookingId = SCOPE_IDENTITY();

    INSERT INTO Tickets
        (BookingId, EventSeatId, EventId, UnitPrice, TicketCode, Status)
    VALUES
        (@BookingId, @SeatId, @EventId, 25.00,
         CONCAT(@Suffix, '-1'), 'Active');

    PRINT 'PASS: Valid relational records inserted';

    -- Test 1: Invalid foreign key
    BEGIN TRY
        INSERT INTO TicketCategories (EventId, Name, Price)
        VALUES (-1, 'Invalid', 25.00);

        THROW 51001, 'FAIL: Invalid foreign key accepted', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() <> 547 THROW;
        PRINT 'PASS: Invalid foreign key rejected';
    END CATCH;

    -- Test 2: Duplicate active seat allocation
    BEGIN TRY
        INSERT INTO Tickets
            (BookingId, EventSeatId, EventId, UnitPrice, TicketCode, Status)
        VALUES
            (@BookingId, @SeatId, @EventId, 25.00,
             CONCAT(@Suffix, '-2'), 'Active');

        THROW 51002, 'FAIL: Duplicate active seat accepted', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() NOT IN (2601, 2627) THROW;
        PRINT 'PASS: Duplicate active seat rejected';
    END CATCH;

    -- Test 3: Negative ticket price
    BEGIN TRY
        INSERT INTO TicketCategories (EventId, Name, Price)
        VALUES (@EventId, 'Negative Price', -10.00);

        THROW 51003, 'FAIL: Negative price accepted', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() <> 547 THROW;
        PRINT 'PASS: Negative price rejected';
    END CATCH;

    -- Test 4: Duplicate email
    BEGIN TRY
        INSERT INTO Users
            (FullName, Email, PasswordHash, Role, IsActive, CreatedAtUtc)
        VALUES
            ('Duplicate User', CONCAT(@Suffix, '@example.com'),
             'TEST_ONLY', 'Customer', 1, SYSUTCDATETIME());

        THROW 51004, 'FAIL: Duplicate email accepted', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() NOT IN (2601, 2627) THROW;
        PRINT 'PASS: Duplicate email rejected';
    END CATCH;

    -- Test 5: Cross-event seat allocation
    DECLARE @OtherEventId INT;

    INSERT INTO Events
        (OrganizerId, VenueId, Title, Description, Category,
         StartAtUtc, EndAtUtc, Status)
    VALUES
        (@UserId, @VenueId, 'Other Event', 'Test', 'Community',
         DATEADD(DAY, 3, SYSUTCDATETIME()),
         DATEADD(DAY, 4, SYSUTCDATETIME()), 'Published');

    SET @OtherEventId = SCOPE_IDENTITY();

    BEGIN TRY
        INSERT INTO EventSeats (EventId, TicketCategoryId, SeatLabel)
        VALUES (@OtherEventId, @CategoryId, 'B1');

        THROW 51005, 'FAIL: Cross-event category accepted', 1;
    END TRY
    BEGIN CATCH
        IF ERROR_NUMBER() <> 547 THROW;
        PRINT 'PASS: Cross-event category rejected';
    END CATCH;

    -- Test 6: Cancelled tickets do not block rebooking
    UPDATE Tickets
    SET Status = 'Cancelled'
    WHERE TicketCode = CONCAT(@Suffix, '-1');

    INSERT INTO Tickets
        (BookingId, EventSeatId, EventId, UnitPrice, TicketCode, Status)
    VALUES
        (@BookingId, @SeatId, @EventId, 25.00,
         CONCAT(@Suffix, '-3'), 'Active');

    PRINT 'PASS: Cancelled seat can be reallocated';

    ROLLBACK TRANSACTION;

    PRINT 'ALL VALIDATION TESTS PASSED';
    PRINT 'Temporary test records rolled back';

END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;

