using Mnemo.Entities;
using Mnemo.Services.RepetitionService.TaskObjects.TaskTypes;

namespace Mnemo.Services.RepetitionService.Providers.TaskTypeProviders
{
    public class FixedOrderTaskTypeProvider : ITaskTypeProvider
    {
        private readonly TaskType[] _order = { TaskType.Flashcard, TaskType.TextInput, TaskType.SingleChoice };
        private int _index = 0;


        public TaskType GetType(double easinessFactor)
        {
            return _order[_index++ % _order.Length];
        }
    }
}
