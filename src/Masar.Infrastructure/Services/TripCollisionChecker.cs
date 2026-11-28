using Masar.Application.Common.Interfaces;
using Masar.Domain.RouteSegments;
using Masar.Domain.Trips;
using Microsoft.EntityFrameworkCore;

namespace Masar.Infrastructure.Services;

public class TripCollisionChecker(IAppDbContext context) : ITripCollisionChecker
{
    // هامش الأمان الزمني المعتمد بين الرحلات (5 دقائق)
    private static readonly TimeSpan SafetyBuffer = TimeSpan.FromMinutes(5);

    public async Task<bool> HasCollisionAsync(
        List<SegmentOccupancy> newTripOccupancies,
        DateTime overallStartTime,
        DateTime overallEndTime,
        CancellationToken ct,
        Guid? excludeTripId = null
        )
    {
        // إذا لم تكن هناك مقاطع مشغولة للرحلة الجديدة فلا يوجد تعارض
        if (newTripOccupancies is null || newTripOccupancies.Count == 0)
            return false;

        // نوسّع النافذة الزمنية العامة للرحلة بهامش الأمان (5 دقائق قبل وبعد)
        // حتى لا نفوّت أي رحلة قريبة من حدود البداية أو النهاية
        var bufferedStart = overallStartTime - SafetyBuffer;
        var bufferedEnd = overallEndTime + SafetyBuffer;

        // جلب الرحلات الفعالة فقط (تجاهل Completed و Cancelled والمحذوفة IsDelete)
        // والتي تتقاطع زمنياً مع الفترة المطلوبة بعد إضافة هامش الأمان
        var activeOverlappingTrips = await context.Trips
            .AsNoTracking()
            .Include(t => t.TripStops)
            .Where(t =>
                !t.IsDelete &&
                t.Status != TripStatus.Completed &&
                t.Status != TripStatus.Cancelled &&
                (!excludeTripId.HasValue || t.Id != excludeTripId.Value) &&
                t.DepartureTime < bufferedEnd &&
                t.EstimatedArrivalTime > bufferedStart)
            .ToListAsync(ct);

        if (activeOverlappingTrips.Count == 0)
            return false;

        // جلب مقاطع السكك المعرّفة في النظام لتحديد نوع السكة (Single أم Double)
        var routeSegments = await context.RouteSegments
            .AsNoTracking()
            .ToListAsync(ct);

        // استخراج فترات إشغال المقاطع لكل رحلة فعالة متقاطعة
        foreach (var existingTrip in activeOverlappingTrips)
        {
            var existingOccupancies = ExtractSegmentOccupancies(existingTrip);

            foreach (var newOcc in newTripOccupancies)
            {
                foreach (var existOcc in existingOccupancies)
                {
                    // تحديد هل المقطعان يمثلان نفس الوصلة بين محطتين (بغض النظر عن الاتجاه)
                    bool sameStationPair =
                        (newOcc.FirstStationId == existOcc.FirstStationId &&
                         newOcc.SecondStationId == existOcc.SecondStationId) ||
                        (newOcc.FirstStationId == existOcc.SecondStationId &&
                         newOcc.SecondStationId == existOcc.FirstStationId);

                    if (!sameStationPair)
                        continue;

                    // فحص هل يوجد تداخل زمني بين إشغال الرحلة الجديدة والرحلة القائمة مع هامش 5 دقائق
                    bool hasTimeOverlapWithBuffer =
                        newOcc.EntryTime < (existOcc.ExitTime + SafetyBuffer) &&
                        existOcc.EntryTime < (newOcc.ExitTime + SafetyBuffer);

                    if (!hasTimeOverlapWithBuffer)
                        continue;

                    // تحديد هل الرحلة الجديدة تسير بعكس اتجاه الرحلة القائمة على نفس الوصلة
                    bool isOppositeDirection =
                        newOcc.FirstStationId == existOcc.SecondStationId &&
                        newOcc.SecondStationId == existOcc.FirstStationId;

                    // تحديد هل الرحلة الجديدة تسير بنفس الاتجاه على نفس الوصلة
                    bool isSameDirection =
                        newOcc.FirstStationId == existOcc.FirstStationId &&
                        newOcc.SecondStationId == existOcc.SecondStationId;

                    // معرفة نوع السكة بين هاتين المحطتين (الافتراضي Single إذا لم يُحدَّد خلاف ذلك)
                    var trackType = GetTrackType(
                        routeSegments,
                        newOcc.FirstStationId,
                        newOcc.SecondStationId);

                    // الحالة 1: سير بعكس الاتجاه على سكة مفردة (Single) -> خطر اصطدام مباشر
                    if (isOppositeDirection && trackType == TrackType.Single)
                    {
                        return true;
                    }

                    // الحالة 2: سير بنفس الاتجاه مع تداخل زمني ضمن الهامش ->
                    // يشمل احتمال لحاق قطار أسرع بقطار أبطأ أمامه أو تداخل حركتهما على المقطع
                    if (isSameDirection)
                    {
                        // إذا كانت الرحلة القائمة تبدأ قبل أو مع الرحلة الجديدة (أو تتقاطع معها زمنياً ضمن الهامش)
                        // فقد يلحق القطار الأسرع بالقطار الأبطأ أو يتصادم معه
                        bool fasterTrainOvertakingRisk =
                            existOcc.EntryTime <= newOcc.ExitTime &&
                            newOcc.EntryTime < (existOcc.ExitTime + SafetyBuffer);

                        if (fasterTrainOvertakingRisk)
                        {
                            return true;
                        }
                    }
                }
            }
        }

        return false;
    }

    /// <summary>
    /// يبحث عن نوع السكة (Single / Double) بين محطتين بغض النظر عن ترتيب First/Second في الجدول.
    /// </summary>
    private static TrackType GetTrackType(
        List<RouteSegment> segments,
        Guid stationA,
        Guid stationB)
    {
        var segment = segments.FirstOrDefault(s =>
            (s.FirstStationId == stationA && s.SecondStationId == stationB) ||
            (s.FirstStationId == stationB && s.SecondStationId == stationA));

        return segment?.TrackType ?? TrackType.Single;
    }

    /// <summary>
    /// يحوّل رحلة (مع محطات توقفها المرتبة) إلى قائمة فترات إشغال لكل مقطع بين محطتين متتاليتين.
    /// </summary>
    private static List<SegmentOccupancy> ExtractSegmentOccupancies(Trip trip)
    {
        var occupancies = new List<SegmentOccupancy>();
        var sortedStops = trip.TripStops.OrderBy(s => s.StopOrder).ToList();

        // بداية الرحلة من محطة الانطلاق
        DateTime currentDeparture = trip.DepartureTime;

        for (int i = 0; i < sortedStops.Count; i++)
        {
            Guid prevStationId = i == 0 ? trip.OriginStationId : sortedStops[i - 1].StationId;
            var currentStop = sortedStops[i];

            // حماية في حال وجود أوقات غير منطقية (وصول قبل أو مساوٍ للانطلاق)
            DateTime arrivalAtStop = currentStop.ScheduledArrival < currentDeparture
                ? currentDeparture
                : currentStop.ScheduledArrival;

            occupancies.Add(new SegmentOccupancy(
                prevStationId,
                currentStop.StationId,
                currentDeparture,
                arrivalAtStop
            ));

            // المغادرة من المحطة الحالية بعد زمن الانتظار (DwellTimeMinutes)
            currentDeparture = arrivalAtStop.AddMinutes(currentStop.DwellTimeMinutes);
        }

        // المقطع الأخير من آخر محطة توقف (أو من محطة الانطلاق إذا لم توجد محطات توقف) إلى محطة الوصول النهائية
        Guid lastStationId = sortedStops.Count > 0
            ? sortedStops.Last().StationId
            : trip.OriginStationId;

        DateTime finalArrival = trip.EstimatedArrivalTime < currentDeparture
            ? currentDeparture
            : trip.EstimatedArrivalTime;

        occupancies.Add(new SegmentOccupancy(
            lastStationId,
            trip.DestinationStationId,
            currentDeparture,
            finalArrival
        ));

        return occupancies;
    }
}