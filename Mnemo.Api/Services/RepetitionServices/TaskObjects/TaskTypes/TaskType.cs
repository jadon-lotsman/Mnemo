using System.Runtime.Serialization;
using System.Text.Json.Serialization;

namespace Mnemo.Services.RepetitionService.TaskObjects.TaskTypes
{
    public enum TaskType
    {
        Flashcard,
        TextInput,
        SingleChoice
    }
}
