using DormHub.Application.Shared;
using DormHub.Domain.Billing;

namespace DormHub.Application.Billing;

/// <summary>FR-04.1: record the monthly meter reading of a room and enforce BR-05.</summary>
public class MeterReadingService(
    IUtilityMeterReadingRepository readings,
    IResidencyLookup residency,
    IUnitOfWork unitOfWork,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
{
    public async Task<MeterReadingResult> RecordAsync(RecordMeterReadingCommand command, CancellationToken ct = default)
    {
        var month = BillingMonth.Parse(command.BillingMonth);

        if (await residency.GetRoomNumberAsync(command.RoomId, ct) is null)
            throw new NotFoundException("ROOM_NOT_FOUND", "Room not found.");

        // BR-05: only one reading per room per billing month.
        if (await readings.GetAsync(command.RoomId, month, ct) is not null)
            throw new DuplicateBillPeriodException($"A meter reading for room {command.RoomId} in {month} already exists.");

        // The old index comes from the previous period; only the very first reading of a room needs it from the caller.
        int electricOld, waterOld;
        var previous = await readings.GetLatestBeforeAsync(command.RoomId, month, ct);
        if (previous is not null)
        {
            electricOld = previous.ElectricNew;
            waterOld = previous.WaterNew;
        }
        else if (command.ElectricOldIndex is { } e && command.WaterOldIndex is { } w)
        {
            electricOld = e;
            waterOld = w;
        }
        else
        {
            throw new InvalidMeterReadingException("The first reading of a room must include the initial old indexes.");
        }

        var reading = UtilityMeterReading.Create(
            command.RoomId, month, electricOld, command.ElectricNewIndex, waterOld, command.WaterNewIndex,
            currentUser.UserId, timeProvider.GetUtcNow().UtcDateTime);

        await readings.AddAsync(reading, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return reading.ToResult();
    }
}
