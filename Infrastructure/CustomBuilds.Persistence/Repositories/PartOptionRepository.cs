using CustomBuilds.Domain.Entities;

namespace CustomBuilds.Persistence.Repositories;

public sealed class PartOptionRepository(ApplicationDbContext db) : Repository<PartOption>(db);
