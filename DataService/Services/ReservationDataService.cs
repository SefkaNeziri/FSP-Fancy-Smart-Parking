using DataService.Data;
using Fsp.Data.Grpc;
using Grpc.Core;
using static DataService.Mapping.ProtoMapper;

namespace DataService.Services;

public sealed class ReservationDataService(ReservationRepository reservations) : ReservationData.ReservationDataBase
{
    public override async Task<ReservationMessage> GetReservationById(IdRequest request, ServerCallContext context) =>
        ToMessage(await reservations.GetByIdAsync(RequiredId(request.Id, "id")));

    public override async Task<ReservationList> ListReservations(ListReservationsRequest request, ServerCallContext context)
    {
        var reply = new ReservationList();
        List<Reservation> found = await reservations.ListAsync(OptionalId(request.DriverId), request.Statuses.ToList());
        reply.Reservations.AddRange(found.Select(ToMessage));
        return reply;
    }

    public override async Task<ReservationMessage> FindActiveReservationForSpot(IdRequest request, ServerCallContext context) =>
        ToMessage(await reservations.FindActiveForSpotAsync(RequiredId(request.Id, "id")));

    public override async Task<ReservationMessage> CreateReservation(ReservationMessage request, ServerCallContext context) =>
        ToMessage(await reservations.CreateAsync(ToEntity(request)));

    public override async Task<CancelReservationReply> CancelReservation(IdRequest request, ServerCallContext context)
    {
        (Reservation reservation, bool refunded) = await reservations.CancelAsync(RequiredId(request.Id, "id"));
        return new CancelReservationReply { Reservation = ToMessage(reservation), Refunded = refunded };
    }
}
