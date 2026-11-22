using MediatR;

namespace SlipStream.Feeds.Core.Sessions.Queries;

public sealed record GetSessionsQuery(Guid id) : IRequest;

public class GetSessionsQueryHandler : IRequestHandler<GetSessionsQuery>
{
    public Task Handle(GetSessionsQuery request, CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}