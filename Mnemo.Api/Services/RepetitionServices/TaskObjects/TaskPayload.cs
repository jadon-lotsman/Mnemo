using Mnemo.Services.RepetitionService.TaskObjects.TaskTypes;

namespace Mnemo.Services.RepetitionServices.TaskObjects
{
    public readonly record struct TaskPayload(Guid Nonce, Guid EntryId, int TaskTypeInt, long Timestamp) { }
}
