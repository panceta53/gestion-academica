using Academic.Application.Common.Results;

namespace Academic.Application.Common.Handlers;

public interface IQueryHandler<in TQuery, TResponse>
{
    Task<Result<TResponse>> HandleAsync(TQuery query, CancellationToken cancellationToken = default);
}
