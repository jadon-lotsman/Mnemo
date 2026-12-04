using Mnemo.Services.RepetitionService.TaskObjects.TaskTypes;
using Mnemo.Services.RepetitionServices.TaskObjects;
using Mnemo.Shared.Enums;

namespace Mnemo.Services.RepetitionService.TaskObjects
{
    public abstract class TaskObject
    {
        public string Prompt { get; }
        public PartOfSpeech? PromptPos { get; }

        public TaskObject(string prompt, PartOfSpeech? promptPos)
        {
            Prompt = prompt;
            PromptPos = promptPos;
        }
    }

    public sealed class FlashcardTaskObject : TaskObject
    {
        public string FactAnswer { get; }

        public FlashcardTaskObject(string prompt, PartOfSpeech? promptPos, string factAnswer) : base(prompt, promptPos)
        {
            FactAnswer = factAnswer;
        }
    }

    public sealed class TextInputTaskObject : TaskObject
    {
        public string[] ExpectedAnswers { get; }

        public TextInputTaskObject(string prompt, PartOfSpeech? promptPos, string[] expected) : base(prompt, promptPos)
        {
            ExpectedAnswers = expected;
        }
    }
    public sealed class SingleChoiceTaskObject : TaskObject
    {
        public string[] Options { get; }
        public string ExpectedAnswer { get; }

        public SingleChoiceTaskObject(string prompt, PartOfSpeech? promptPos, string[] options, string expected) : base(prompt, promptPos)
        {
            Options = options;
            ExpectedAnswer = expected;
        }
    }
}
