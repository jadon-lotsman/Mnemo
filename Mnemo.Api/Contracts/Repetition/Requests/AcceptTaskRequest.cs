using Mnemo.Services.RepetitionService.TaskObjects.TaskTypes;
using Mnemo.Services.RepetitionServices.TaskObjects;
using System.Text.Json.Serialization;

namespace Mnemo.Contracts.Repetition.Requests
{
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
    [JsonDerivedType(typeof(AcceptFlashcardTaskRequest), "flashcard")]
    [JsonDerivedType(typeof(AcceptTextInputTaskRequest), "text_input")]
    [JsonDerivedType(typeof(AcceptSingleChoiceTaskRequest), "single_choice")]
    public abstract class AcceptTaskRequest
    {
        public TaskPayload Payload { get; set; }
        public required string Signature { get; set; }
    }

    public class AcceptFlashcardTaskRequest : AcceptTaskRequest
    {
        public required int QualityRate { get; set; }
    }

    public class AcceptTextInputTaskRequest : AcceptTaskRequest
    {
        public required string TextInput { get; set; }
    }

    public class AcceptSingleChoiceTaskRequest : AcceptTaskRequest
    {
        public required int OptionIndex { get; set; }
    }
}
