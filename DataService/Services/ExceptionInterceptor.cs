using DataService.Data;
using Grpc.Core;
using Grpc.Core.Interceptors;
using Npgsql;

namespace DataService.Services;

/// <summary>
/// Turns exceptions from the repositories into gRPC status codes, so the calling server
/// (Java or Admin backend) can react with the right HTTP status for its own clients.
/// </summary>
public sealed class ExceptionInterceptor(ILogger<ExceptionInterceptor> logger) : Interceptor
{
    public override async Task<TResponse> UnaryServerHandler<TRequest, TResponse>(
        TRequest request,
        ServerCallContext context,
        UnaryServerMethod<TRequest, TResponse> continuation)
    {
        try
        {
            return await continuation(request, context);
        }
        catch (RpcException)
        {
            throw;
        }
        catch (NotFoundException e)
        {
            throw new RpcException(new Status(StatusCode.NotFound, e.Message));
        }
        catch (ConflictException e)
        {
            throw new RpcException(new Status(StatusCode.FailedPrecondition, e.Message));
        }
        catch (ArgumentException e)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, e.Message));
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new RpcException(new Status(StatusCode.AlreadyExists, "A record with the same value already exists"));
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.ForeignKeyViolation)
        {
            throw new RpcException(new Status(StatusCode.FailedPrecondition,
                "The record is linked to other data (for example reservations) or refers to data that does not exist"));
        }
        catch (PostgresException e) when (e.SqlState is PostgresErrorCodes.InvalidTextRepresentation
                                              or PostgresErrorCodes.CheckViolation
                                              or PostgresErrorCodes.NotNullViolation)
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, e.MessageText));
        }
        catch (NpgsqlException e)
        {
            logger.LogError(e, "Database error in {Method}", context.Method);
            throw new RpcException(new Status(StatusCode.Unavailable, "The database is not reachable"));
        }
        catch (Exception e)
        {
            logger.LogError(e, "Unexpected error in {Method}", context.Method);
            throw new RpcException(new Status(StatusCode.Internal, "Unexpected error in the Data Service"));
        }
    }
}
