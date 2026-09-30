using Domain.Entities;
using IDataAccess;

namespace TestAPI;

internal sealed class EnrollmentReadBarrier
{
    private readonly TaskCompletionSource _bothHaveRead = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private int _reads;

    public int Reads => _reads;

    public async Task WaitAfterReadingAsync()
    {
        var reads = Interlocked.Increment(ref _reads);
        if(reads == 2)
        {
            _bothHaveRead.TrySetResult();
        }

        if(reads <= 2)
        {
            await _bothHaveRead.Task.WaitAsync(TimeSpan.FromSeconds(20));
        }
    }
}

internal sealed class CoordinatedEnrollmentRepository(IEnrollmentRepository repository, EnrollmentReadBarrier barrier)
    : IEnrollmentRepository
{
    public Task AddAsync(Enrollment enrollment) => repository.AddAsync(enrollment);

    public Task<Enrollment?> GetByIdAsync(Guid id) => repository.GetByIdAsync(id);

    public Task UpdateAsync(Enrollment enrollment) => repository.UpdateAsync(enrollment);

    public Task<IReadOnlyList<Enrollment>> GetAllAsync(EnrollmentFilter filter) => repository.GetAllAsync(filter);

    public Task<bool> ExistsAcceptedAsync(Guid playerId, Guid tournamentId)
        => repository.ExistsAcceptedAsync(playerId, tournamentId);

    public async Task<int> CountAcceptedAsync(Guid tournamentId)
    {
        var count = await repository.CountAcceptedAsync(tournamentId);
        await barrier.WaitAfterReadingAsync();
        return count;
    }

    public async Task<IReadOnlyList<User>> GetAcceptedPlayersWithoutSkillAsync(Guid tournamentId, Guid skillId)
    {
        var players = await repository.GetAcceptedPlayersWithoutSkillAsync(tournamentId, skillId);
        await barrier.WaitAfterReadingAsync();
        return players;
    }
}
