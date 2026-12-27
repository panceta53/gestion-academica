using Academic.Application.Common.Results;

namespace Academic.Application.Common.Handlers;

public interface ICommandHandler<in TCommand, TResponse>
{
    Task<Result<TResponse>> HandleAsync(TCommand command, CancellationToken cancellationToken = default);
}
