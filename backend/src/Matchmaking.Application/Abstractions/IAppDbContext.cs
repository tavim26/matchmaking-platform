using Matchmaking.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Matchmaking.Application.Abstractions;

public interface IAppDbContext
{
    DbSet<Player> Players { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}