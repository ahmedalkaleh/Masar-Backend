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

            DECLARE @Now datetime2 = SYSUTCDATETIME();
            DECLARE @NowOffset datetimeoffset = TODATETIMEOFFSET(@Now, '+00:00');
            DECLARE @PassengerUserId uniqueidentifier;
            DECLARE @AdditionalPassengerUserId uniqueidentifier;

            DECLARE @StaffUserId uniqueidentifier;
            DECLARE @AdditionalStaffUserId uniqueidentifier;

            -- Get two Passenger users
            ;WITH PassengerUsers AS
            (
                SELECT
                    Id,
                    ROW_NUMBER() OVER (ORDER BY Id) AS RowNum
                FROM [masar].[dbo].[User]
                WHERE Role = 'Passenger'
            )
            SELECT
                @PassengerUserId =
                    MAX(CASE WHEN RowNum = 1 THEN Id END),
                @AdditionalPassengerUserId =
                    MAX(CASE WHEN RowNum = 2 THEN Id END)
            FROM PassengerUsers
            WHERE RowNum <= 2;


            -- Get two Staff users
            ;WITH StaffUsers AS
            (
                SELECT
                    Id,
                    ROW_NUMBER() OVER (ORDER BY Id) AS RowNum
                FROM [masar].[dbo].[User]
                WHERE Role = 'Staff'
            )
            SELECT
                @StaffUserId =
                    MAX(CASE WHEN RowNum = 1 THEN Id END),
                @AdditionalStaffUserId =
                    MAX(CASE WHEN RowNum = 2 THEN Id END)
            FROM StaffUsers
            WHERE RowNum <= 2;


            -- Validate required users
            IF @PassengerUserId IS NULL
               OR @AdditionalPassengerUserId IS NULL
            BEGIN
                THROW 50001, 'At least two Passenger users are required.', 1;
            END;

            IF @StaffUserId IS NULL
               OR @AdditionalStaffUserId IS NULL
            BEGIN
                THROW 50002, 'At least two Staff users are required.', 1;
            END;
            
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
                ('10000000-0000-0000-0000-000000000005', 'MASAR-TR-005', N'قطار الرقة التجريبي', 'Passenger', 120, 0, 0, '77777777-7777-7777-7777-777777777777', @NowOffset),
                ('10000000-0000-0000-0000-000000000006', 'MASAR-TR-006', N'قطار دمشق الإضافي', 'Passenger', 140, 0, 0, '11111111-1111-1111-1111-111111111111', @NowOffset),
                ('10000000-0000-0000-0000-000000000007', 'MASAR-TR-007', N'قطار حمص الإضافي', 'Passenger', 130, 0, 0, '22222222-2222-2222-2222-222222222222', @NowOffset),
                ('10000000-0000-0000-0000-000000000008', 'MASAR-TR-008', N'قطار حلب الإضافي', 'Passenger', 150, 0, 0, '44444444-4444-4444-4444-444444444444', @NowOffset),
                ('10000000-0000-0000-0000-000000000009', 'MASAR-TR-009', N'قطار الساحل الإضافي', 'Passenger', 120, 0, 0, '55555555-5555-5555-5555-555555555555', @NowOffset),
                ('10000000-0000-0000-0000-000000000010', 'MASAR-TR-010', N'قطار الشرق الإضافي', 'Passenger', 140, 0, 0, '77777777-7777-7777-7777-777777777777', @NowOffset);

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

            -- One carriage for each original train and two carriages for each additional train; every carriage has 32 seats.
            INSERT INTO dbo.Carriages (Id, TrainID, CarriageNumber, TotalSeats, IsDelete, CreatedAt)
            VALUES
                ('10000000-0000-0000-0000-000000000201', '10000000-0000-0000-0000-000000000001', 1, 32, 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000202', '10000000-0000-0000-0000-000000000002', 1, 32, 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000203', '10000000-0000-0000-0000-000000000003', 1, 32, 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000204', '10000000-0000-0000-0000-000000000004', 1, 32, 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000205', '10000000-0000-0000-0000-000000000005', 1, 32, 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000206', '10000000-0000-0000-0000-000000000006', 1, 32, 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000207', '10000000-0000-0000-0000-000000000006', 2, 32, 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000208', '10000000-0000-0000-0000-000000000007', 1, 32, 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000209', '10000000-0000-0000-0000-000000000007', 2, 32, 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000210', '10000000-0000-0000-0000-000000000008', 1, 32, 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000211', '10000000-0000-0000-0000-000000000008', 2, 32, 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000212', '10000000-0000-0000-0000-000000000009', 1, 32, 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000213', '10000000-0000-0000-0000-000000000009', 2, 32, 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000214', '10000000-0000-0000-0000-000000000010', 1, 32, 0, @NowOffset),
                ('10000000-0000-0000-0000-000000000215', '10000000-0000-0000-0000-000000000010', 2, 32, 0, @NowOffset);

            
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
                UNION ALL SELECT 2
                UNION ALL SELECT 3
                UNION ALL SELECT 4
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
            

            INSERT INTO dbo.RouteTemplates (Id, TemplateName, StartStationID, EndStationID, CreatedAt)
            VALUES
                ('30000000-0000-0000-0000-000000000001','Damascus-Aleppo','11111111-1111-1111-1111-111111111111','44444444-4444-4444-4444-444444444444',@NowOffset),
                ('30000000-0000-0000-0000-000000000002','Homs-Aleppo','22222222-2222-2222-2222-222222222222','44444444-4444-4444-4444-444444444444',@NowOffset),
                ('30000000-0000-0000-0000-000000000003','Aleppo-DeirEzZor','44444444-4444-4444-4444-444444444444','88888888-8888-8888-8888-888888888888',@NowOffset),
                ('30000000-0000-0000-0000-000000000004','Latakia-Tartus','55555555-5555-5555-5555-555555555555','66666666-6666-6666-6666-666666666666',@NowOffset),
                ('30000000-0000-0000-0000-000000000005','Raqqa-Qamishli','77777777-7777-7777-7777-777777777777','99999999-9999-9999-9999-999999999999',@NowOffset),
                ('30000000-0000-0000-0000-000000000006','Aleppo-Damascus-Return','44444444-4444-4444-4444-444444444444','11111111-1111-1111-1111-111111111111',@NowOffset),
                ('30000000-0000-0000-0000-000000000007','Aleppo-Homs-Return','44444444-4444-4444-4444-444444444444','22222222-2222-2222-2222-222222222222',@NowOffset),
                ('30000000-0000-0000-0000-000000000008','DeirEzZor-Aleppo-Return','88888888-8888-8888-8888-888888888888','44444444-4444-4444-4444-444444444444',@NowOffset),
                ('30000000-0000-0000-0000-000000000009','Tartus-Latakia-Return','66666666-6666-6666-6666-666666666666','55555555-5555-5555-5555-555555555555',@NowOffset),
                ('30000000-0000-0000-0000-000000000010','Qamishli-Raqqa-Return','99999999-9999-9999-9999-999999999999','77777777-7777-7777-7777-777777777777',@NowOffset);

            INSERT INTO dbo.RouteTemplateStops (Id, RouteTemplateID, StationID, StopOrder, CreatedAt)
            VALUES
                ('31000000-0000-0000-0000-000000000002','30000000-0000-0000-0000-000000000001','22222222-2222-2222-2222-222222222222',2,@NowOffset),
                ('31000000-0000-0000-0000-000000000003','30000000-0000-0000-0000-000000000001','33333333-3333-3333-3333-333333333333',3,@NowOffset),
                ('31000000-0000-0000-0000-000000000006','30000000-0000-0000-0000-000000000002','33333333-3333-3333-3333-333333333333',2,@NowOffset),
                ('31000000-0000-0000-0000-000000000009','30000000-0000-0000-0000-000000000003','77777777-7777-7777-7777-777777777777',2,@NowOffset),
                ('31000000-0000-0000-0000-000000000012','30000000-0000-0000-0000-000000000004','aaaaa111-1111-1111-1111-111111111111',2,@NowOffset),
                ('31000000-0000-0000-0000-000000000013','30000000-0000-0000-0000-000000000004','bbbbb222-2222-2222-2222-222222222222',3,@NowOffset),
                ('31000000-0000-0000-0000-000000000016','30000000-0000-0000-0000-000000000005','88888888-8888-8888-8888-888888888888',2,@NowOffset),
                ('31000000-0000-0000-0000-000000000019','30000000-0000-0000-0000-000000000006','33333333-3333-3333-3333-333333333333',2,@NowOffset),
                ('31000000-0000-0000-0000-000000000020','30000000-0000-0000-0000-000000000006','22222222-2222-2222-2222-222222222222',3,@NowOffset),
                ('31000000-0000-0000-0000-000000000023','30000000-0000-0000-0000-000000000007','33333333-3333-3333-3333-333333333333',2,@NowOffset),
                ('31000000-0000-0000-0000-000000000026','30000000-0000-0000-0000-000000000008','77777777-7777-7777-7777-777777777777',2,@NowOffset),
                ('31000000-0000-0000-0000-000000000029','30000000-0000-0000-0000-000000000009','bbbbb222-2222-2222-2222-222222222222',2,@NowOffset),
                ('31000000-0000-0000-0000-000000000030','30000000-0000-0000-0000-000000000009','aaaaa111-1111-1111-1111-111111111111',3,@NowOffset),
                ('31000000-0000-0000-0000-000000000033','30000000-0000-0000-0000-000000000010','88888888-8888-8888-8888-888888888888',2,@NowOffset);

            INSERT INTO dbo.Trips
                (Id, TrainID, OriginStationID, DestinationStationID, DepartureTime, EstimatedArrivalTime, ActualArrivalTime, Status, IsDelete, CreatedAt)
            VALUES
                ('40000000-0000-0000-0000-000000000001','10000000-0000-0000-0000-000000000001','11111111-1111-1111-1111-111111111111','44444444-4444-4444-4444-444444444444',DATEADD(minute,-45,@Now),DATEADD(hour,5,@Now),NULL,'OnTheWay',0,@NowOffset),
                ('40000000-0000-0000-0000-000000000002','10000000-0000-0000-0000-000000000002','22222222-2222-2222-2222-222222222222','44444444-4444-4444-4444-444444444444',DATEADD(hour,24,@Now),DATEADD(hour,28,@Now),NULL,'Scheduled',0,@NowOffset),
                ('40000000-0000-0000-0000-000000000003','10000000-0000-0000-0000-000000000003','44444444-4444-4444-4444-444444444444','88888888-8888-8888-8888-888888888888',DATEADD(hour,24,@Now),DATEADD(hour,29,@Now),NULL,'Scheduled',0,@NowOffset),
                ('40000000-0000-0000-0000-000000000004','10000000-0000-0000-0000-000000000004','55555555-5555-5555-5555-555555555555','66666666-6666-6666-6666-666666666666',DATEADD(hour,48,@Now),DATEADD(hour,52,@Now),NULL,'Scheduled',0,@NowOffset),
                ('40000000-0000-0000-0000-000000000005','10000000-0000-0000-0000-000000000005','77777777-7777-7777-7777-777777777777','99999999-9999-9999-9999-999999999999',DATEADD(hour,48,@Now),DATEADD(hour,55,@Now),NULL,'Scheduled',0,@NowOffset),
                ('40000000-0000-0000-0000-000000000006','10000000-0000-0000-0000-000000000006','44444444-4444-4444-4444-444444444444','11111111-1111-1111-1111-111111111111',DATEADD(minute,1440,@Now),DATEADD(minute,1560,@Now),NULL,'Scheduled',0,@NowOffset),
                ('40000000-0000-0000-0000-000000000007','10000000-0000-0000-0000-000000000007','22222222-2222-2222-2222-222222222222','44444444-4444-4444-4444-444444444444',DATEADD(minute,-60,@Now),DATEADD(minute,90,@Now),NULL,'OnTheWay',0,@NowOffset),
                ('40000000-0000-0000-0000-000000000008','10000000-0000-0000-0000-000000000008','44444444-4444-4444-4444-444444444444','88888888-8888-8888-8888-888888888888',DATEADD(minute,-4320,@Now),DATEADD(minute,-4060,@Now),DATEADD(minute,-4060,@Now),'Completed',0,@NowOffset),
                ('40000000-0000-0000-0000-000000000009','10000000-0000-0000-0000-000000000009','55555555-5555-5555-5555-555555555555','66666666-6666-6666-6666-666666666666',DATEADD(minute,2880,@Now),DATEADD(minute,2970,@Now),NULL,'Cancelled',0,@NowOffset),
                ('40000000-0000-0000-0000-000000000010','10000000-0000-0000-0000-000000000010','77777777-7777-7777-7777-777777777777','99999999-9999-9999-9999-999999999999',DATEADD(minute,-7200,@Now),DATEADD(minute,-6910,@Now),DATEADD(minute,-6900,@Now),'Completed',0,@NowOffset),
                ('40000000-0000-0000-0000-000000000011','10000000-0000-0000-0000-000000000006','11111111-1111-1111-1111-111111111111','44444444-4444-4444-4444-444444444444',DATEADD(minute,-2880,@Now),DATEADD(minute,-2610,@Now),DATEADD(minute,-2590,@Now),'Completed',0,@NowOffset),
                ('40000000-0000-0000-0000-000000000012','10000000-0000-0000-0000-000000000007','22222222-2222-2222-2222-222222222222','44444444-4444-4444-4444-444444444444',DATEADD(minute,5760,@Now),DATEADD(minute,5910,@Now),NULL,'Cancelled',0,@NowOffset),
                ('40000000-0000-0000-0000-000000000013','10000000-0000-0000-0000-000000000008','44444444-4444-4444-4444-444444444444','88888888-8888-8888-8888-888888888888',DATEADD(minute,7200,@Now),DATEADD(minute,7460,@Now),NULL,'Scheduled',0,@NowOffset),
                ('40000000-0000-0000-0000-000000000014','10000000-0000-0000-0000-000000000009','55555555-5555-5555-5555-555555555555','66666666-6666-6666-6666-666666666666',DATEADD(minute,-30,@Now),DATEADD(minute,60,@Now),NULL,'OnTheWay',0,@NowOffset),
                ('40000000-0000-0000-0000-000000000015','10000000-0000-0000-0000-000000000010','77777777-7777-7777-7777-777777777777','99999999-9999-9999-9999-999999999999',DATEADD(minute,8640,@Now),DATEADD(minute,8930,@Now),NULL,'Scheduled',0,@NowOffset);

            INSERT INTO dbo.TripStops
                (Id, TripID, StationID, StopOrder, ScheduledArrival, ScheduledDeparture, DwellTimeMinutes, IsDelete, CreatedAt)
            VALUES
                ('41000000-0000-0000-0000-000000000002','40000000-0000-0000-0000-000000000001','22222222-2222-2222-2222-222222222222',2,DATEADD(minute,60,@Now),DATEADD(minute,70,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000003','40000000-0000-0000-0000-000000000001','33333333-3333-3333-3333-333333333333',3,DATEADD(minute,120,@Now),DATEADD(minute,130,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000006','40000000-0000-0000-0000-000000000002','33333333-3333-3333-3333-333333333333',2,DATEADD(hour,25,@Now),DATEADD(minute,1510,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000009','40000000-0000-0000-0000-000000000003','77777777-7777-7777-7777-777777777777',2,DATEADD(hour,27,@Now),DATEADD(minute,1630,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000012','40000000-0000-0000-0000-000000000004','aaaaa111-1111-1111-1111-111111111111',2,DATEADD(hour,49,@Now),DATEADD(minute,2950,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000013','40000000-0000-0000-0000-000000000004','bbbbb222-2222-2222-2222-222222222222',3,DATEADD(hour,50,@Now),DATEADD(minute,3010,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000016','40000000-0000-0000-0000-000000000005','88888888-8888-8888-8888-888888888888',2,DATEADD(hour,51,@Now),DATEADD(minute,3070,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000018','40000000-0000-0000-0000-000000000006','33333333-3333-3333-3333-333333333333',1,DATEADD(minute,1440,@Now),DATEADD(minute,1445,@Now),5,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000019','40000000-0000-0000-0000-000000000006','22222222-2222-2222-2222-222222222222',2,DATEADD(minute,1560,@Now),DATEADD(minute,1560,@Now),0,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000021','40000000-0000-0000-0000-000000000007','33333333-3333-3333-3333-333333333333',2,DATEADD(minute,-20,@Now),DATEADD(minute,-10,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000024','40000000-0000-0000-0000-000000000008','77777777-7777-7777-7777-777777777777',2,DATEADD(minute,-4170,@Now),DATEADD(minute,-4160,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000027','40000000-0000-0000-0000-000000000009','aaaaa111-1111-1111-1111-111111111111',2,DATEADD(minute,2905,@Now),DATEADD(minute,2915,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000028','40000000-0000-0000-0000-000000000009','bbbbb222-2222-2222-2222-222222222222',3,DATEADD(minute,2935,@Now),DATEADD(minute,2945,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000031','40000000-0000-0000-0000-000000000010','88888888-8888-8888-8888-888888888888',2,DATEADD(minute,-7090,@Now),DATEADD(minute,-7080,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000034','40000000-0000-0000-0000-000000000011','22222222-2222-2222-2222-222222222222',2,DATEADD(minute,-2760,@Now),DATEADD(minute,-2750,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000035','40000000-0000-0000-0000-000000000011','33333333-3333-3333-3333-333333333333',3,DATEADD(minute,-2720,@Now),DATEADD(minute,-2710,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000038','40000000-0000-0000-0000-000000000012','33333333-3333-3333-3333-333333333333',2,DATEADD(minute,5800,@Now),DATEADD(minute,5810,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000041','40000000-0000-0000-0000-000000000013','77777777-7777-7777-7777-777777777777',2,DATEADD(minute,7350,@Now),DATEADD(minute,7360,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000044','40000000-0000-0000-0000-000000000014','aaaaa111-1111-1111-1111-111111111111',2,DATEADD(minute,-5,@Now),DATEADD(minute,5,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000045','40000000-0000-0000-0000-000000000014','bbbbb222-2222-2222-2222-222222222222',3,DATEADD(minute,25,@Now),DATEADD(minute,35,@Now),10,0,@NowOffset),
                ('41000000-0000-0000-0000-000000000048','40000000-0000-0000-0000-000000000015','88888888-8888-8888-8888-888888888888',2,DATEADD(minute,8750,@Now),DATEADD(minute,8760,@Now),10,0,@NowOffset);

            INSERT INTO dbo.TrainLiveLocations
                (Id, TripID, CurrentSegmentID, ProgressPercentage, CurrentLatitude, CurrentLongitude, CurrentSpeedKMH, LastUpdatedUTCDatetime2, IsDelete, CreatedAt)
            VALUES
                ('42000000-0000-0000-0000-000000000001','40000000-0000-0000-0000-000000000001','10000000-0000-0000-0000-000000000100',20.0,34.0921,36.7631,95.00,@Now,0,@NowOffset),
                ('42000000-0000-0000-0000-000000000002','40000000-0000-0000-0000-000000000007','10000000-0000-0000-0000-000000000101',48.0,34.950000,36.740000,88.00,@Now,0,@NowOffset),
                ('42000000-0000-0000-0000-000000000003','40000000-0000-0000-0000-000000000014','10000000-0000-0000-0000-000000000104',22.0,35.400000,35.900000,72.00,@Now,0,@NowOffset);

            -- Assign the supplied staff member to all demo trips when the custom User row exists.
            IF EXISTS (SELECT 1 FROM dbo.[User] WHERE Id = @StaffUserId AND Role = 'Staff')
            BEGIN
                INSERT INTO dbo.TripStaffAssignments (Id, TripID, StaffUserID, AssignedAtUtc, IsActive, CreatedAt)
                VALUES
                    ('43000000-0000-0000-0000-000000000001','40000000-0000-0000-0000-000000000001',@StaffUserId,@Now,1,@NowOffset),
                    ('43000000-0000-0000-0000-000000000002','40000000-0000-0000-0000-000000000002',@StaffUserId,@Now,1,@NowOffset),
                    ('43000000-0000-0000-0000-000000000003','40000000-0000-0000-0000-000000000003',@StaffUserId,@Now,1,@NowOffset),
                    ('43000000-0000-0000-0000-000000000004','40000000-0000-0000-0000-000000000004',@StaffUserId,@Now,1,@NowOffset),
                    ('43000000-0000-0000-0000-000000000005','40000000-0000-0000-0000-000000000005',@StaffUserId,@Now,1,@NowOffset),
                    ('43000000-0000-0000-0000-000000000006','40000000-0000-0000-0000-000000000006',@StaffUserId,@Now,1,@NowOffset),
                    ('43000000-0000-0000-0000-000000000007','40000000-0000-0000-0000-000000000007',@StaffUserId,@Now,1,@NowOffset),
                    ('43000000-0000-0000-0000-000000000008','40000000-0000-0000-0000-000000000008',@StaffUserId,@Now,1,@NowOffset),
                    ('43000000-0000-0000-0000-000000000009','40000000-0000-0000-0000-000000000009',@AdditionalStaffUserId,@Now,1,@NowOffset),
                    ('43000000-0000-0000-0000-000000000010','40000000-0000-0000-0000-000000000010',@AdditionalStaffUserId,@Now,1,@NowOffset),
                    ('43000000-0000-0000-0000-000000000011','40000000-0000-0000-0000-000000000011',@AdditionalStaffUserId,@Now,1,@NowOffset),
                    ('43000000-0000-0000-0000-000000000012','40000000-0000-0000-0000-000000000012',@AdditionalStaffUserId,@Now,1,@NowOffset),
                    ('43000000-0000-0000-0000-000000000013','40000000-0000-0000-0000-000000000013',@AdditionalStaffUserId,@Now,1,@NowOffset),
                    ('43000000-0000-0000-0000-000000000014','40000000-0000-0000-0000-000000000014',@AdditionalStaffUserId,@Now,1,@NowOffset),
                    ('43000000-0000-0000-0000-000000000015','40000000-0000-0000-0000-000000000015',@AdditionalStaffUserId,@Now,1,@NowOffset);
            END
            ELSE
                PRINT 'Provided staff user ID was not found or does not have Role=''Staff''; staff assignments skipped.';

            -- Existing passenger: paid, pending, used and arrived ticket scenarios.
            IF EXISTS (SELECT 1 FROM dbo.[User] WHERE Id = @PassengerUserId AND Role = 'Passenger')
            BEGIN
                INSERT INTO dbo.Bookings
                    (Id, BookingReference, UserID, TripID, BoardingStationID, AlightingStationID, TotalPrice, PaymentStatus, PaidAt, ExpiresAt, IsDelete, CreatedAt)
                VALUES
                    ('50000000-0000-0000-0000-000000000001','MSR-DEMO-001',@PassengerUserId,'40000000-0000-0000-0000-000000000001','11111111-1111-1111-1111-111111111111','22222222-2222-2222-2222-222222222222',160500.00,'Paid',DATEADD(minute,-30,@Now),DATEADD(day,1,@Now),0,@NowOffset),
                    ('50000000-0000-0000-0000-000000000002','MSR-DEMO-002',@PassengerUserId,'40000000-0000-0000-0000-000000000006','11111111-1111-1111-1111-111111111111','22222222-2222-2222-2222-222222222222',160500.00,'Pending',NULL,DATEADD(minute,15,@Now),0,@NowOffset),
                    ('50000000-0000-0000-0000-000000000003','MSR-DEMO-003',@PassengerUserId,'40000000-0000-0000-0000-000000000007','22222222-2222-2222-2222-222222222222','44444444-4444-4444-4444-444444444444',185000.00,'Paid',DATEADD(day,-1,@Now),DATEADD(day,1,@Now),0,@NowOffset),
                    ('50000000-0000-0000-0000-000000000004','MSR-DEMO-004',@PassengerUserId,'40000000-0000-0000-0000-000000000008','44444444-4444-4444-4444-444444444444','88888888-8888-8888-8888-888888888888',320000.00,'Paid',DATEADD(day,-3,@Now),DATEADD(day,-2,@Now),0,@NowOffset);

                INSERT INTO dbo.Tickets
                    (Id, BookingID, SeatID, Fullname, StartStopOrder, EndStopOrder, Price, QRCodeHash, Status, IsUsed, BoardedAt, IsDelete, CreatedAt)
                VALUES
                    ('51000000-0000-0000-0000-000000000001','50000000-0000-0000-0000-000000000001',(SELECT TOP (1) Id FROM dbo.Seats WHERE CarriageID='10000000-0000-0000-0000-000000000201' AND SeatNumber='1-1' AND IsDelete=0),N'Demo Passenger One',1,2,160500.00,'MASAR-DEMO-QR-0001','Confirmed',0,NULL,0,@NowOffset),
                    ('51000000-0000-0000-0000-000000000002','50000000-0000-0000-0000-000000000002',(SELECT TOP (1) Id FROM dbo.Seats WHERE CarriageID='10000000-0000-0000-0000-000000000206' AND SeatNumber='1-1' AND IsDelete=0),N'Demo Passenger One',1,2,160500.00,'MASAR-DEMO-QR-0002','Pending',0,NULL,0,@NowOffset),
                    ('51000000-0000-0000-0000-000000000003','50000000-0000-0000-0000-000000000003',(SELECT TOP (1) Id FROM dbo.Seats WHERE CarriageID='10000000-0000-0000-0000-000000000208' AND SeatNumber='1-1' AND IsDelete=0),N'Demo Passenger One',1,3,185000.00,'MASAR-DEMO-QR-0003','Used',1,DATEADD(minute,-20,@Now),0,@NowOffset),
                    ('51000000-0000-0000-0000-000000000004','50000000-0000-0000-0000-000000000004',(SELECT TOP (1) Id FROM dbo.Seats WHERE CarriageID='10000000-0000-0000-0000-000000000210' AND SeatNumber='1-1' AND IsDelete=0),N'Demo Passenger One',1,3,320000.00,'MASAR-DEMO-QR-0004','Arrived',1,DATEADD(day,-2,@Now),0,@NowOffset);
            END
            ELSE
                PRINT 'Original passenger user ID was not found or does not have Role=''Passenger''; first passenger bookings skipped.';

            -- Additional passenger: confirmed, pending, expired and cancelled ticket scenarios.
            IF EXISTS (SELECT 1 FROM dbo.[User] WHERE Id = @AdditionalPassengerUserId AND Role = 'Passenger')
            BEGIN
                INSERT INTO dbo.Bookings
                    (Id, BookingReference, UserID, TripID, BoardingStationID, AlightingStationID, TotalPrice, PaymentStatus, PaidAt, ExpiresAt, IsDelete, CreatedAt)
                VALUES
                    ('50000000-0000-0000-0000-000000000005','MSR-DEMO-005',@AdditionalPassengerUserId,'40000000-0000-0000-0000-000000000013','44444444-4444-4444-4444-444444444444','88888888-8888-8888-8888-888888888888',640000.00,'Paid',DATEADD(hour,-2,@Now),DATEADD(day,1,@Now),0,@NowOffset),
                    ('50000000-0000-0000-0000-000000000006','MSR-DEMO-006',@AdditionalPassengerUserId,'40000000-0000-0000-0000-000000000015','77777777-7777-7777-7777-777777777777','99999999-9999-9999-9999-999999999999',330000.00,'Pending',NULL,DATEADD(minute,15,@Now),0,@NowOffset),
                    ('50000000-0000-0000-0000-000000000007','MSR-DEMO-007',@AdditionalPassengerUserId,'40000000-0000-0000-0000-000000000015','77777777-7777-7777-7777-777777777777','99999999-9999-9999-9999-999999999999',330000.00,'Expired',NULL,DATEADD(hour,-2,@Now),0,@NowOffset),
                    ('50000000-0000-0000-0000-000000000008','MSR-DEMO-008',@AdditionalPassengerUserId,'40000000-0000-0000-0000-000000000012','22222222-2222-2222-2222-222222222222','44444444-4444-4444-4444-444444444444',185000.00,'Failed',NULL,DATEADD(hour,-1,@Now),0,@NowOffset);

                INSERT INTO dbo.Tickets
                    (Id, BookingID, SeatID, Fullname, StartStopOrder, EndStopOrder, Price, QRCodeHash, Status, IsUsed, BoardedAt, IsDelete, CreatedAt)
                VALUES
                    ('51000000-0000-0000-0000-000000000005','50000000-0000-0000-0000-000000000005',(SELECT TOP (1) Id FROM dbo.Seats WHERE CarriageID='10000000-0000-0000-0000-000000000210' AND SeatNumber='1-2' AND IsDelete=0),N'Demo Passenger Two',1,3,320000.00,'MASAR-DEMO-QR-0005','Confirmed',0,NULL,0,@NowOffset),
                    ('51000000-0000-0000-0000-000000000009','50000000-0000-0000-0000-000000000005',(SELECT TOP (1) Id FROM dbo.Seats WHERE CarriageID='10000000-0000-0000-0000-000000000210' AND SeatNumber='1-3' AND IsDelete=0),N'Demo Passenger Three',1,3,320000.00,'MASAR-DEMO-QR-0009','Confirmed',0,NULL,0,@NowOffset),
                    ('51000000-0000-0000-0000-000000000006','50000000-0000-0000-0000-000000000006',(SELECT TOP (1) Id FROM dbo.Seats WHERE CarriageID='10000000-0000-0000-0000-000000000214' AND SeatNumber='1-1' AND IsDelete=0),N'Demo Passenger Two',1,3,330000.00,'MASAR-DEMO-QR-0006','Pending',0,NULL,0,@NowOffset),
                    ('51000000-0000-0000-0000-000000000007','50000000-0000-0000-0000-000000000007',(SELECT TOP (1) Id FROM dbo.Seats WHERE CarriageID='10000000-0000-0000-0000-000000000214' AND SeatNumber='1-2' AND IsDelete=0),N'Demo Passenger Two',1,3,330000.00,'MASAR-DEMO-QR-0007','Expired',0,NULL,0,@NowOffset),
                    ('51000000-0000-0000-0000-000000000008','50000000-0000-0000-0000-000000000008',(SELECT TOP (1) Id FROM dbo.Seats WHERE CarriageID='10000000-0000-0000-0000-000000000208' AND SeatNumber='1-2' AND IsDelete=0),N'Demo Passenger Two',1,3,185000.00,'MASAR-DEMO-QR-0008','Cancelled',0,NULL,0,@NowOffset);
            END
            ELSE
                PRINT 'Additional passenger user ID was not found or does not have Role=''Passenger''; additional passenger bookings skipped.';

            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        throw new NotSupportedException("This destructive seed migration is irreversible. Restore a database backup to recover the previous operational data.");
    }
}
