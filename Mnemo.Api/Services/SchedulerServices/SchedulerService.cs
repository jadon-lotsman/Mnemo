using Microsoft.EntityFrameworkCore;
using Mnemo.Entities;
using Mnemo.Infrastructure.Queries;
using Mnemo.Infrastructure.RequestResults;
using Mnemo.Shared.Extensions;

namespace Mnemo.Services.SchedulerServices
{
    public class SchedulerService
    {
        private readonly GlossaryEntryQueries _entryQueries;

        public SchedulerService(GlossaryEntryQueries entryQueries)
        {
            _entryQueries = entryQueries;
        }


        public async Task<RequestResult<List<GlossaryEntry>>> GetEntriesQueueAsync(int userId)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            var entries = await _entryQueries.GetByOwnerIdQuery(userId)
                .OrderBy(e =>
                    e.RepetitionState != null && e.RepetitionState.RepetitionCounter == 0 ? 0
                    : e.RepetitionState == null ? 1
                    : e.RepetitionState.NextRepetitionAt == today ? 2
                    : e.RepetitionState.NextRepetitionAt < today ? 3
                    : 4)
                .ThenBy(e => e.RepetitionState == null
                    ? DateOnly.MinValue
                    : e.RepetitionState.NextRepetitionAt)
                .ThenBy(e => e.Id)
                .Take(5)
                .ToListAsync();

            return RequestResult<List<GlossaryEntry>>.Success(entries);
        }

        public Task CreateOrUpdateStateAsync(int userId, Guid entryId, int quality)
        {
            return Task.CompletedTask;
        }
    }
}
