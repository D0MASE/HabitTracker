using HabitTracker.Application.Exceptions;
using HabitTracker.Application.Interfaces;
using Microsoft.EntityFrameworkCore;
using Npgsql;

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
        // Database errors are translated into an Application exception,
        // so the API answers 409 instead of 500 and the upper layers don't need to know about PostgreSQL.
        try
        {
            return await _dbContext.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException("The resource was changed or deleted by another request.");
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new ConflictException("A record with the same unique values already exists.");
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.ForeignKeyViolation })
        {
            throw new ConflictException("The related resource does not exist.");
        }
    }
}
