using DataService.Data;
using Fsp.Data.Grpc;
using Grpc.Core;
using static DataService.Mapping.ProtoMapper;

namespace DataService.Services;

public sealed class PaymentDataService(PaymentRepository payments) : PaymentData.PaymentDataBase
{
    public override async Task<PaymentMessage> GetPaymentById(IdRequest request, ServerCallContext context) =>
        ToMessage(await payments.GetByIdAsync(RequiredId(request.Id, "id")));

    public override async Task<PaymentList> ListPaymentsByReservation(IdRequest request, ServerCallContext context)
    {
        var reply = new PaymentList();
        reply.Payments.AddRange((await payments.ListByReservationAsync(RequiredId(request.Id, "id"))).Select(ToMessage));
        return reply;
    }

    public override async Task<PaymentMessage> RecordPayment(PaymentMessage request, ServerCallContext context) =>
        ToMessage(await payments.RecordAsync(ToEntity(request)));
}
