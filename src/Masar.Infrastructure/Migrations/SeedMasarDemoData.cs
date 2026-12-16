using System;
using Masar.Infrastructure.Context;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Masar.Infrastructure.Migrations;

[DbContext(typeof(MasarDbContext))]
[Migration("20261217210000_SeedMasarDemoData")]
public partial class SeedMasarDemoData : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            SET NOCOUNT ON;

            -- Keep Persons, User, all AspNet* tables and RefreshTokens untouched.
            -- Delete only operational/demo data, in FK-safe order.
            DELETE FROM dbo.Tickets;
            DELETE FROM dbo.Bookings;
            DELETE FROM dbo.TrainLiveLocations;
            DELETE FROM dbo.TripStaffAssignments;
            DELETE FROM dbo.TripStops;
            DELETE FROM dbo.Seats;
            DELETE FROM dbo.Carriages;
            DELETE FROM dbo.Trips;
            DELETE FROM dbo.RouteTemplateStops;
            DELETE FROM dbo.RouteTemplates;
            DELETE FROM dbo.RouteSegments;
            DELETE FROM dbo.Trains;
            DELETE FROM dbo.Stations;
            DELETE FROM dbo.SystemAuditLogs;

            DECLARE @Now datetime2 = SYSUTCDATETIME();
            DECLARE @NowOffset datetimeoffset = TODATETIMEOFFSET(@Now, '+00:00');
            DECLARE @PassengerUserId uniqueidentifier = '6ec55e59-af0d-469d-b54d-49df89a7f607';
            DECLARE @StaffUserId uniqueidentifier = 'd0109f1d-0e7f-4bc9-9db1-6993d58f69b0';
            DECLARE @DemoSeatId uniqueidentifier = NULL;
            DECLARE @DemoTicketPrice decimal(18,2) = 160500.00;

            INSERT INTO dbo.Stations
                (Id, NameAr, NameEn, Latitude, Longitude, Governorate, CustomsDelayMinutes, IsDelete, CreatedAt)
            VALUES
                ('11111111-1111-1111-1111-111111111111', N'دمشق القدم', 'Damascus Al-Qadam', 33.513800, 36.276500, N'دمشق', 0, 0, @NowOffset),
                ('22222222-2222-2222-2222-222222222222', N'حمص', 'Homs', 34.732400, 36.713700, N'حمص', 0, 0, @NowOffset),
                ('33333333-3333-3333-3333-333333333333', N'حماة', 'Hama', 35.132300, 36.753500, N'حماة', 0, 0, @NowOffset),
                ('44444444-4444-4444-4444-444444444444', N'حلب', 'Aleppo', 36.202100, 37.134300, N'حلب', 0, 0, @NowOffset),
                ('55555555-5555-5555-5555-555555555555', N'اللاذقية', 'Latakia', 35.531700, 35.790400, N'اللاذقية', 0, 0, @NowOffset),
                ('66666666-6666-6666-6666-666666666666', N'طرطوس', 'Tartus', 34.889000, 35.886600, N'طرطوس', 0, 0, @NowOffset),
                ('77777777-7777-7777-7777-777777777777', N'الرقة', 'Raqqa', 35.952800, 39.006500, N'الرقة', 0, 0, @NowOffset),
                ('88888888-8888-8888-8888-888888888888', N'دير الزور', 'Deir ez-Zor', 35.335900, 40.148000, N'دير الزور', 0, 0, @NowOffset),
                ('99999999-9999-9999-9999-999999999999', N'القامشلي', 'Qamishli', 37.049600, 41.217700, N'الحسكة', 0, 0, @NowOffset),
                ('aaaaa111-1111-1111-1111-111111111111', N'جبلة', 'Jableh', 35.361900, 35.923900, N'اللاذقية', 0, 0, @NowOffset),
                ('bbbbb222-2222-2222-2222-222222222222', N'بانياس', 'Baniyas', 35.183300, 35.950000, N'طرطوس', 0, 0, @NowOffset),
                ('ccccc333-3333-3333-3333-333333333333', N'العكاري', 'Al-Akari', 34.650000, 36.383300, N'حمص', 0, 0, @NowOffset),
                ('ddddd444-4444-4444-4444-444444444444', N'تدمر', 'Palmyra', 34.562300, 38.277800, N'حمص', 0, 0, @NowOffset);

            INSERT INTO dbo.Trains
                (Id, Code, Name, TrainType, MaxSpeedKMH, Status, IsDelete, CurrentStationId, CreatedAt)
            VALUES
                ('10000000-0000-0000-0000-000000000001', 'MASAR-TR-001', N'قطار دمشق التجريبي', 'Passenger', 120, 0, 0, '11111111-1111-1111-1111-111111111111', @NowOffset),
                ('10000000-0000-0000-0000-000000000002', 'MASAR-TR-002', N'قطار حمص التجريبي', 'Passenger', 120, 0, 0, '22222222-2222-2222-2222-222222222222', @NowOffset),
                ('10000000-0000-0000-0000-000000000003', 'MASAR-TR-003', N'قطار حلب التجريبي', 'Passenger', 120, 0, 0, '44444444-4444-4444-4444-444444444444', @NowOffset),
                ('10000000-0000-0000-0000-000000000004', 'MASAR-TR-004', N'قطار اللاذقية التجريبي', 'Passenger', 120, 0, 0, '55555555-5555-5555-5555-555555555555', @NowOffset),
                ('10000000-0000-0000-0000-000000000005', 'MASAR-TR-005', N'قطار الرقة التجريبي', 'Passenger', 120, 0, 0, '77777777-7777-7777-7777-777777777777', @NowOffset);

            INSERT INTO dbo.RouteSegments
                (Id, FirstStationId, SecondStationId, TrackType, DistanceKM, EstPassengerTimeMin, CorridorName, IsDelete, CreatedAt)
            VALUES
                ('10000000-0000-0000-0000-000000000100', '11111111-1111-1111-1111-111111111111', '22222222-2222-2222-2222-222222222222', 'Single', 160.5, 120, 'Corridor-South-Center', 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000101', '22222222-2222-2222-2222-222222222222', '33333333-3333-3333-3333-333333333333', 'Single', 45, 40, 'Corridor-Center', 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000102', '33333333-3333-3333-3333-333333333333', '44444444-4444-4444-4444-444444444444', 'Single', 140, 110, 'Corridor-Center-North', 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000103', '44444444-4444-4444-4444-444444444444', '55555555-5555-5555-5555-555555555555', 'Single', 185, 160, 'Corridor-North-Coast', 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000104', '55555555-5555-5555-5555-555555555555', 'aaaaa111-1111-1111-1111-111111111111', 'Single', 25, 25, 'Corridor-Coast_1', 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000105', 'aaaaa111-1111-1111-1111-111111111111', 'bbbbb222-2222-2222-2222-222222222222', 'Single', 30, 30, 'Corridor-Coast_2', 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000106', 'bbbbb222-2222-2222-2222-222222222222', '66666666-6666-6666-6666-666666666666', 'Single', 35, 35, 'Corridor-Coast_3', 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000107', '66666666-6666-6666-6666-666666666666', 'ccccc333-3333-3333-3333-333333333333', 'Single', 40, 40, 'Corridor-Coast-Internal', 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000108', 'ccccc333-3333-3333-3333-333333333333', '22222222-2222-2222-2222-222222222222', 'Single', 50, 45, 'Corridor-Internal', 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000109', '44444444-4444-4444-4444-444444444444', '77777777-7777-7777-7777-777777777777', 'Single', 190, 150, 'Corridor-East_1', 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000110', '77777777-7777-7777-7777-777777777777', '88888888-8888-8888-8888-888888888888', 'Single', 130, 110, 'Corridor-East_2', 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000111', '88888888-8888-8888-8888-888888888888', '99999999-9999-9999-9999-999999999999', 'Single', 200, 180, 'Corridor-Northeast', 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000112', '22222222-2222-2222-2222-222222222222', 'ddddd444-4444-4444-4444-444444444444', 'Single', 160, 130, 'Corridor-Desert', 0, @NowOffset);

            -- One carriage and 16 seats for each seeded train.
            INSERT INTO dbo.Carriages (Id, TrainID, CarriageNumber, TotalSeats, IsDelete, CreatedAt)
            VALUES
                ('10000000-0000-0000-0000-000000000201', '10000000-0000-0000-0000-000000000001', 1, 16, 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000202', '10000000-0000-0000-0000-000000000002', 1, 16, 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000203', '10000000-0000-0000-0000-000000000003', 1, 16, 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000204', '10000000-0000-0000-0000-000000000004', 1, 16, 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000205', '10000000-0000-0000-0000-000000000005', 1, 16, 0, @NowOffset);

            
            ;WITH CarriageRows AS
            (
                SELECT
                    Id,
                    ROW_NUMBER() OVER (ORDER BY CarriageNumber, Id) AS CarriageNo
                FROM dbo.Carriages
            ),
            SeatRows AS
            (
                SELECT 1 AS RowNo
                UNION ALL
                SELECT RowNo + 1
                FROM SeatRows
                WHERE RowNo < 8
            ),
            SeatColumns AS
            (
                SELECT 1 AS ColNo
                UNION ALL
                SELECT 2
                UNION ALL
                SELECT 3
                UNION ALL
                SELECT 4
            )
            INSERT INTO dbo.Seats
            (
                Id,
                CarriageID,
                SeatNumber,
                RowNumber,
                ColumnNumber,
                IsActive,
                IsDelete,
                CreatedAt
            )
            SELECT
                CONVERT(uniqueidentifier,
                    CONCAT(
                        '20000000-0000-0000-0000-',
                        RIGHT(
                            '000000000000' +
                            CONVERT(varchar(12),
                                c.CarriageNo * 1000 + r.RowNo * 10 + sc.ColNo
                            ),
                            12
                        )
                    )
                ),
                c.Id,
                CONCAT(r.RowNo, '-', sc.ColNo),
                CONVERT(varchar(2), r.RowNo),
                sc.ColNo,
                1,
                0,
                @NowOffset
            FROM CarriageRows c
            CROSS JOIN SeatRows r
            CROSS JOIN SeatColumns sc
            OPTION (MAXRECURSION 15);
            

            -- Resolve the demo seat by its actual business key instead of hard-coding its generated GUID.
            SELECT @DemoSeatId = s.Id
            FROM dbo.Seats AS s
            WHERE s.CarriageID = '10000000-0000-0000-0000-000000000201'
              AND s.SeatNumber = '1-1'
              AND s.IsActive = 1
              AND s.IsDelete = 0;

            INSERT INTO dbo.RouteTemplates (Id, TemplateName, StartStationID, EndStationID, CreatedAt)
            VALUES
                ('30000000-0000-0000-0000-000000000001','Damascus-Aleppo','11111111-1111-1111-1111-111111111111','44444444-4444-4444-4444-444444444444',@NowOffset),
                ('30000000-0000-0000-0000-000000000002','Homs-Aleppo','22222222-2222-2222-2222-222222222222','44444444-4444-4444-4444-444444444444',@NowOffset),
                ('30000000-0000-0000-0000-000000000003','Aleppo-DeirEzZor','44444444-4444-4444-4444-444444444444','88888888-8888-8888-8888-888888888888',@NowOffset),
                ('30000000-0000-0000-0000-000000000004','Latakia-Tartus','55555555-5555-5555-5555-555555555555','66666666-6666-6666-6666-666666666666',@NowOffset),
                ('30000000-0000-0000-0000-000000000005','Raqqa-Qamishli','77777777-7777-7777-7777-777777777777','99999999-9999-9999-9999-999999999999',@NowOffset);

            INSERT INTO dbo.RouteTemplateStops (Id, RouteTemplateID, StationID, StopOrder, CreatedAt)
            VALUES
                ('31000000-0000-0000-0000-000000000002','30000000-0000-0000-0000-000000000001','22222222-2222-2222-2222-222222222222',2,@NowOffset),
                ('31000000-0000-0000-0000-000000000003','30000000-0000-0000-0000-000000000001','33333333-3333-3333-3333-333333333333',3,@NowOffset),
                ('31000000-0000-0000-0000-000000000006','30000000-0000-0000-0000-000000000002','33333333-3333-3333-3333-333333333333',2,@NowOffset),
                ('31000000-0000-0000-0000-000000000009','30000000-0000-0000-0000-000000000003','77777777-7777-7777-7777-777777777777',2,@NowOffset),
                ('31000000-0000-0000-0000-000000000012','30000000-0000-0000-0000-000000000004','aaaaa111-1111-1111-1111-111111111111',2,@NowOffset),
                ('31000000-0000-0000-0000-000000000013','30000000-0000-0000-0000-000000000004','bbbbb222-2222-2222-2222-222222222222',3,@NowOffset),
                ('31000000-0000-0000-0000-000000000016','30000000-0000-0000-0000-000000000005','88888888-8888-8888-8888-888888888888',2,@NowOffset);

            INSERT INTO dbo.Trips
                (Id, TrainID, OriginStationID, DestinationStationID, DepartureTime, EstimatedArrivalTime, ActualArrivalTime, Status, IsDelete, CreatedAt)
            VALUES
                ('40000000-0000-0000-0000-000000000001','10000000-0000-0000-0000-000000000001','11111111-1111-1111-1111-111111111111','44444444-4444-4444-4444-444444444444',DATEADD(minute,-45,@Now),DATEADD(hour,5,@Now),NULL,'OnTheWay',0,@NowOffset),
                ('40000000-0000-0000-0000-000000000002','10000000-0000-0000-0000-000000000002','22222222-2222-2222-2222-222222222222','44444444-4444-4444-4444-444444444444',DATEADD(hour,24,@Now),DATEADD(hour,28,@Now),NULL,'Scheduled',0,@NowOffset),
                ('40000000-0000-0000-0000-000000000003','10000000-0000-0000-0000-000000000003','44444444-4444-4444-4444-444444444444','88888888-8888-8888-8888-888888888888',DATEADD(hour,24,@Now),DATEADD(hour,29,@Now),NULL,'Scheduled',0,@NowOffset),
                ('40000000-0000-0000-0000-000000000004','10000000-0000-0000-0000-000000000004','55555555-5555-5555-5555-555555555555','66666666-6666-6666-6666-666666666666',DATEADD(hour,48,@Now),DATEADD(hour,52,@Now),NULL,'Scheduled',0,@NowOffset),
                ('40000000-0000-0000-0000-000000000005','10000000-0000-0000-0000-000000000005','77777777-7777-7777-7777-777777777777','99999999-9999-9999-9999-999999999999',DATEADD(hour,48,@Now),DATEADD(hour,55,@Now),NULL,'Scheduled',0,@NowOffset);

            INSERT INTO dbo.TripStops
                (Id, TripID, StationID, StopOrder, ScheduledArrival, ScheduledDeparture, DwellTimeMinutes, IsDelete, CreatedAt)
            VALUES
                ('41000000-0000-0000-0000-000000000001','40000000-0000-0000-0000-000000000001','11111111-1111-1111-1111-111111111111',1,DATEADD(minute,-45,@Now),DATEADD(minute,-40,@Now),5,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000002','40000000-0000-0000-0000-000000000001','22222222-2222-2222-2222-222222222222',2,DATEADD(minute,60,@Now),DATEADD(minute,70,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000003','40000000-0000-0000-0000-000000000001','33333333-3333-3333-3333-333333333333',3,DATEADD(minute,120,@Now),DATEADD(minute,130,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000004','40000000-0000-0000-0000-000000000001','44444444-4444-4444-4444-444444444444',4,DATEADD(hour,5,@Now),DATEADD(hour,5,@Now),0,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000005','40000000-0000-0000-0000-000000000002','22222222-2222-2222-2222-222222222222',1,DATEADD(hour,24,@Now),DATEADD(minute,1445,@Now),5,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000006','40000000-0000-0000-0000-000000000002','33333333-3333-3333-3333-333333333333',2,DATEADD(hour,25,@Now),DATEADD(minute,1510,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000007','40000000-0000-0000-0000-000000000002','44444444-4444-4444-4444-444444444444',3,DATEADD(hour,28,@Now),DATEADD(hour,28,@Now),0,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000008','40000000-0000-0000-0000-000000000003','44444444-4444-4444-4444-444444444444',1,DATEADD(hour,24,@Now),DATEADD(minute,1445,@Now),5,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000009','40000000-0000-0000-0000-000000000003','77777777-7777-7777-7777-777777777777',2,DATEADD(hour,27,@Now),DATEADD(minute,1630,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000010','40000000-0000-0000-0000-000000000003','88888888-8888-8888-8888-888888888888',3,DATEADD(hour,29,@Now),DATEADD(hour,29,@Now),0,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000011','40000000-0000-0000-0000-000000000004','55555555-5555-5555-5555-555555555555',1,DATEADD(hour,48,@Now),DATEADD(minute,2885,@Now),5,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000012','40000000-0000-0000-0000-000000000004','aaaaa111-1111-1111-1111-111111111111',2,DATEADD(hour,49,@Now),DATEADD(minute,2950,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000013','40000000-0000-0000-0000-000000000004','bbbbb222-2222-2222-2222-222222222222',3,DATEADD(hour,50,@Now),DATEADD(minute,3010,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000014','40000000-0000-0000-0000-000000000004','66666666-6666-6666-6666-666666666666',4,DATEADD(hour,52,@Now),DATEADD(hour,52,@Now),0,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000015','40000000-0000-0000-0000-000000000005','77777777-7777-7777-7777-777777777777',1,DATEADD(hour,48,@Now),DATEADD(minute,2885,@Now),5,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000016','40000000-0000-0000-0000-000000000005','88888888-8888-8888-8888-888888888888',2,DATEADD(hour,51,@Now),DATEADD(minute,3070,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000017','40000000-0000-0000-0000-000000000005','99999999-9999-9999-9999-999999999999',3,DATEADD(hour,55,@Now),DATEADD(hour,55,@Now),0,0,@NowOffset);

            INSERT INTO dbo.TrainLiveLocations
                (Id, TripID, CurrentSegmentID, ProgressPercentage, CurrentLatitude, CurrentLongitude, CurrentSpeedKMH, LastUpdatedUTCDatetime2, IsDelete, CreatedAt)
            VALUES
                ('42000000-0000-0000-0000-000000000001','40000000-0000-0000-0000-000000000001','10000000-0000-0000-0000-000000000100',35.0,34.0921,36.7631,95.00,@Now,0,@NowOffset);

            -- Assign this staff member to each seeded trip if the custom User row exists.
            IF EXISTS (SELECT 1 FROM dbo.[User] WHERE Id = @StaffUserId AND Role = 'Staff')
            BEGIN
                INSERT INTO dbo.TripStaffAssignments (Id, TripID, StaffUserID, AssignedAtUtc, IsActive, CreatedAt)
                VALUES
                    ('43000000-0000-0000-0000-000000000001','40000000-0000-0000-0000-000000000001',@StaffUserId,@Now,1,@NowOffset),
                    ('43000000-0000-0000-0000-000000000002','40000000-0000-0000-0000-000000000002',@StaffUserId,@Now,1,@NowOffset),
                    ('43000000-0000-0000-0000-000000000003','40000000-0000-0000-0000-000000000003',@StaffUserId,@Now,1,@NowOffset),
                    ('43000000-0000-0000-0000-000000000004','40000000-0000-0000-0000-000000000004',@StaffUserId,@Now,1,@NowOffset),
                    ('43000000-0000-0000-0000-000000000005','40000000-0000-0000-0000-000000000005',@StaffUserId,@Now,1,@NowOffset);
            END
            ELSE
                PRINT 'Staff user ID was not found or does not have Role=''Staff''; staff assignments skipped.';

            -- Passenger booking and ticket are seeded only when the custom User row exists.
            IF EXISTS (SELECT 1 FROM dbo.[User] WHERE Id = @PassengerUserId AND Role = 'Passenger')
            BEGIN
                IF @DemoSeatId IS NULL
                BEGIN
                    ;THROW 51000, 'Seed data failed: demo seat 1-1 was not created for the first carriage.', 1;
                END;

                INSERT INTO dbo.Bookings
                    (Id, BookingReference, UserID, TripID, BoardingStationID, AlightingStationID, TotalPrice, PaymentStatus, PaidAt, ExpiresAt, IsDelete, CreatedAt)
                VALUES
                    ('50000000-0000-0000-0000-000000000001','MSR-DEMO-001',@PassengerUserId,'40000000-0000-0000-0000-000000000001',
                     '11111111-1111-1111-1111-111111111111','22222222-2222-2222-2222-222222222222',@DemoTicketPrice,'Paid',@Now,DATEADD(day,1,@Now),0,@NowOffset);

                INSERT INTO dbo.Tickets
                    (Id, BookingID, SeatID, Fullname, StartStopOrder, EndStopOrder, Price, QRCodeHash, Status, IsUsed, IsDelete, CreatedAt)
                VALUES
                    ('51000000-0000-0000-0000-000000000001','50000000-0000-0000-0000-000000000001',
                     @DemoSeatId,N'Demo Passenger',1,2,@DemoTicketPrice,
                     'MASAR-DEMO-QR-0001','Confirmed',0,0,@NowOffset);
            END
            ELSE
                PRINT 'Passenger user ID was not found or does not have Role=''Passenger''; passenger booking and ticket skipped.';  
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        throw new NotSupportedException("This destructive seed migration is irreversible. Restore a database backup to recover the previous operational data.");
    }
}
