
using HabitTracker.Application.Interfaces;

namespace HabitTracker.Persistence.Data;

internal sealed class UnitOfWork : IUnitOfWork
{
    private readonly HabitTrackerDbContext _dbContext;
    public UnitOfWork(HabitTrackerDbContext dbContext)
    {
        _dbContext = dbContext;
    }
    public async Task<int> SaveChangesAsync(CancellationToken cancellationToken)
    {
        return await _dbContext.SaveChangesAsync(cancellationToken);
    }
}
