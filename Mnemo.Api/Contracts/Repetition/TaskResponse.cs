using Microsoft.Extensions.Options;
using Mnemo.Services.RepetitionService.TaskObjects.TaskTypes;
using Mnemo.Services.RepetitionServices.TaskObjects;
using Mnemo.Shared.Enums;
using System.Security.Cryptography.Xml;
using System.Text.Json.Serialization;

namespace Mnemo.Contracts.Repetition
{
    [JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
    [JsonDerivedType(typeof(FlashcardTaskResponse), "flashcard")]
    [JsonDerivedType(typeof(TextInputTaskResponse), "text_input")]
    [JsonDerivedType(typeof(SingleChoiceTaskResponse), "single_choice")]
    public abstract class TaskResponse
    {
        public string Prompt { get; set; }
        public PartOfSpeech? PromptPos { get; set; }

        public TaskPayload Payload { get; set; }
        public string Signature { get; set; }
    }

    public class FlashcardTaskResponse : TaskResponse
    {
        public string FactAnswer { get; set; }
    }

    public class TextInputTaskResponse : TaskResponse
    {
    }

    public class SingleChoiceTaskResponse : TaskResponse
    {
        public string[] Options { get; set; } = [];
    }
}
