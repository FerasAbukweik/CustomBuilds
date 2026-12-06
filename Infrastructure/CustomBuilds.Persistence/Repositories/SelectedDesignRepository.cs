using CustomBuilds.Application.Contracts.Repositories;
using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Persistence.Repositories;

public sealed class SelectedDesignRepository(ApplicationDbContext db)
    : Repository<SelectedDesign>(db), ISelectedDesignRepository
{
}
