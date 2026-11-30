using Mnemo.Services.RepetitionService.TaskObjects;
using Mnemo.Services.RepetitionService.TaskObjects.TaskTypes;

namespace Mnemo.Services.RepetitionServices.TaskObjects
{
    public static class TaskObjectExtension
    {
        public static TaskType GetTaskType(this TaskObject task) =>
            task switch
            {
                FlashcardTaskObject     => TaskType.Flashcard,
                TextInputTaskObject     => TaskType.TextInput,
                SingleChoiceTaskObject  => TaskType.SingleChoice,
                _ => throw new NotImplementedException(),
            };
    }
}
