using Mnemo.Services.RepetitionService.TaskObjects.TaskTypes;

namespace Mnemo.Services.RepetitionService.Providers.TaskTypeProviders
{
    public interface ITaskTypeProvider
    {
        TaskType GetType(double easinessFactor);
    }
}
