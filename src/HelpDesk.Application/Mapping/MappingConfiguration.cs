using HelpDesk.Application.Tickets.Queries.GetTicketById;
using HelpDesk.Domain.Entities.Tickets;

namespace HelpDesk.Application.Mapping;

public class MappingConfiguration : IRegister
{
    public void Register(TypeAdapterConfig config)
    {
        config.NewConfig<Ticket, GetTicketSummaryResponse>()
            .Map(dest => dest.CategoryName, src => src.Category.Name);

        config.NewConfig<Ticket, GetTicketByIdResponse>()
            .Map(dest => dest.AssigneeName, src => src.Assignee == null ? null : src.Assignee.FullName);
    }
}
