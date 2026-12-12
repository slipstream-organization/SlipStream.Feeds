using MediatR;

namespace SlipStream.Feeds.Core.GetSeasonEvents;

public class GetSeasonEventsQuery : IRequest<Unit>
{
    public int Year { get; set; }
}

public class GetSeasonEventsQueryHandler : IRequestHandler<GetSeasonEventsQuery, Unit>
{
    public Task<Unit> Handle(GetSeasonEventsQuery request, CancellationToken cancellationToken)
    {
        
    }
}