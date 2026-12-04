using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Mnemo.Entities;
using Mnemo.Infrastructure;
using Mnemo.Infrastructure.Queries;
using Mnemo.Infrastructure.RequestResults;
using Mnemo.Infrastructure.RequestResults.ErrorCodes;
using Mnemo.Services.EntityManagementServices;
using Mnemo.Services.Options;
using Mnemo.Shared.Extensions;
using System.Diagnostics;

namespace Mnemo.Services.SchedulerServices
{
    public class SchedulerService
    {
        private readonly IOptions<SchedulerOptions> _sm2;
        private readonly IOptions<BalancerOptions> _blcr;
        private readonly ILogger<SchedulerService> _logger;

        private readonly AppDbContext _context;
        private readonly StateQueries _stateQueries;
        private readonly GlossaryEntryQueries _entryQueries;

        public SchedulerService(
            IOptions<SchedulerOptions> sm2,
            IOptions<BalancerOptions> blcr,
            ILogger<SchedulerService> logger,
            AppDbContext context,
            StateQueries stateQueries,
            GlossaryEntryQueries entryQueries)
        {
            _sm2 = sm2;
            _blcr = blcr;
            _logger = logger;
            _context = context;
            _stateQueries = stateQueries;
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
                .Include(e => e.RepetitionState)
                .ToListAsync();

            return RequestResult<List<GlossaryEntry>>.Success(entries);
        }

        public async Task<RequestResult<bool>> CreateOrUpdateStateAsync(int userId, Guid entryId, double quality)
        {
            _logger.LogInformation("Creation or updating state parameters for entry (EntryId:{EntryId}) from user (UserId:{UserId})", entryId, userId);

            if (quality < _sm2.Value.MinQuality || quality > _sm2.Value.MaxQuality)
            {
                _logger.LogWarning("Quality {Quality} is out of range [{Min}, {Max}] for entry (EntryId:{EntryId})", Math.Round(quality, 1), _sm2.Value.MinQuality, _sm2.Value.MaxQuality, entryId);
                return RequestResult<bool>.Failure(ErrorCode.InvalidData);
            }


            var currentState = await _stateQueries.GetByEntryIdAsync(userId, entryId);
            bool wasNull = currentState == null;
            if (currentState == null)
            {
                if (!await _entryQueries.ExistsByIdAsync(userId, entryId))
                {
                    _logger.LogWarning("Entry (EntryId:{EntryId}) not found for user (UserId:{UserId})", entryId, userId);
                    return RequestResult<bool>.Failure(ErrorCode.EntryNotFound);
                }
                else
                {
                    currentState = new RepetitionState()
                    {
                        EntryId = entryId,
                        EasinessFactor = _sm2.Value.InitEF,
                        RepetitionInterval = _sm2.Value.MinInterval
                    };

                    await _context.RepetitionStates.AddAsync(currentState);
                }
            }

            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            bool isPassing = _sm2.Value.IsPassingQuality(quality);

            if (currentState.IsDueAt(today))
            {
                (int interval, double ef) = ComputeNextState(
                    currentState.EasinessFactor,
                    currentState.RepetitionInterval,
                    currentState.RepetitionCounter,
                    quality);

                currentState.SetState(interval, ef, isPassing, today);
            }
            else
            {
                double efBonus = quality * 0.01d;

                currentState.SetBonus(efBonus, isPassing, today);
            }

            await _context.SaveChangesAsync();

            var operation = wasNull ? "created" : "updated";
            _logger.LogInformation("Successfully {Operation} state for entry (EntryId:{EntryId}) from user (UserId:{UserId})", operation, entryId, userId);

            return RequestResult<bool>.Success(true);
        }

        public (int newInterval, double newEasinessFactor) ComputeNextState(double easinessFactor, int interval, int repetitionCounter, double quality)
        {
            double nextEasinessFactor;
            int nextInterval;

            if (!_sm2.Value.IsPassingQuality(quality))
            {
                nextInterval = _sm2.Value.FirstIntervalDays;
            }
            else
            {
                nextInterval = repetitionCounter switch
                {
                    0 => _sm2.Value.FirstIntervalDays,
                    1 => _sm2.Value.SecondIntervalDays,
                    _ => (int)Math.Ceiling((interval > 0 ? interval : 1) * easinessFactor)
                };

                nextInterval = Math.Clamp(nextInterval, _sm2.Value.MinInterval, _sm2.Value.MaxInterval);
            }

            nextEasinessFactor = easinessFactor + (0.1 - (_sm2.Value.MaxQuality - quality) * (0.08 + (_sm2.Value.MaxQuality - quality) * 0.02));
            nextEasinessFactor = Math.Clamp(nextEasinessFactor, _sm2.Value.MinEF, _sm2.Value.MaxEF);

            return (nextInterval, nextEasinessFactor);
        }


        public async Task BalanceRepetitionStateAsync(int userId)
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow);

            var groups = _stateQueries
                .GetByUserIdQuery(userId)
                .GroupBy(s => s.NextRepetitionAt)
                .ToDictionary(g => g.Key, g => g.ToList());


            int maxPerDay = _blcr.Value.RepetitionTaskCount;

            int totalMoved = 0;
            int totalStates = groups.Values.Sum(list => list.Count);
            int overfilledBefore, overfilledAfter;

            _logger.LogInformation("Starting balance {Count} states from user (UserId:{UserId})", totalStates, userId);

            Stopwatch stopwatch = Stopwatch.StartNew();
            overfilledBefore = groups
                .Count(g => g.Value.Count() > maxPerDay);

            bool changed;
            do
            {
                changed = false;

                var overfilled = groups
                    .Where(g => g.Value.Count() > maxPerDay)
                    .OrderByDescending(g => g.Value.Count())
                    .ThenBy(g => g.Key)
                    .ToList();

                if (!overfilled.Any())
                {
                    _logger.LogDebug("No overfilled days found for user (UserId:{UserId})", userId);
                    break;
                }


                foreach (var day in overfilled)
                {
                    var moveTo = day.Value
                        .OrderBy(s => s.EasinessFactor)
                        .Take(day.Value.Count - maxPerDay)
                        .ToList();

                    var succesfullyMoved = new List<RepetitionState>();

                    foreach (var state in moveTo)
                    {
                        DateOnly? nearest = FindNearestFreeDay(today, state.NextRepetitionAt, groups, maxPerDay);

                        if (nearest.HasValue)
                        {
                            state.NextRepetitionAt = nearest.Value;

                            if (!groups.ContainsKey(nearest.Value))
                                groups[nearest.Value] = new List<RepetitionState>();

                            groups[nearest.Value].Add(state);
                            succesfullyMoved.Add(state);
                            changed = true;
                        }
                        else
                        {
                            break;
                        }
                    }

                    var toRemove = new HashSet<RepetitionState>(succesfullyMoved);
                    day.Value.RemoveAll(toRemove.Contains);

                    totalMoved += toRemove.Count;
                }
            } while (changed);

            overfilledAfter = groups
                .Count(g => g.Value.Count() > maxPerDay);
            stopwatch.Stop();

            _logger.LogDebug("Balance finished with: TotalMoved:{TotalMoved}, OverfilledDays: {before} -> {after}. It took {ElapsedMs} ms for user (UserId:{UserId}). Saving...",
                 totalMoved, overfilledBefore, overfilledAfter, stopwatch.ElapsedMilliseconds, userId);

            await _context.SaveChangesAsync();
            _logger.LogInformation("Successfully balanced for user (UserId:{UserId})", userId);
        }

        private DateOnly? FindNearestFreeDay(DateOnly today, DateOnly original, Dictionary<DateOnly, List<RepetitionState>> groups, int maxCount, int maxOffset = 3)
        {
            for (int offset = 1; offset <= maxOffset; offset++)
            {
                var candidates = new[] { original.AddDays(offset), original.AddDays(-offset) };
                foreach (var date in candidates)
                {
                    if (date <= today) continue;
                    if (!groups.TryGetValue(date, out var list) || list.Count < maxCount)
                        return date;
                }
            }

            return null;
        }
    }
}
