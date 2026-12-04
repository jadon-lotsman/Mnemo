using Microsoft.Extensions.Options;
using Mnemo.Entities;
using Mnemo.Infrastructure.Queries;
using Mnemo.Services.Options;
using Mnemo.Services.RepetitionService.Providers.DistractorProviders;
using Mnemo.Services.RepetitionService.Providers.TaskTypeProviders;
using Mnemo.Services.RepetitionService.TaskObjects;
using Mnemo.Services.RepetitionService.TaskObjects.TaskTypes;
using Mnemo.Shared.Enums;

namespace Mnemo.Services.RepetitionServices
{
    public class GenerationTaskService
    {
        private readonly IOptions<RepetitionOptions> _options;
        private readonly IDistractorProvider _distractorProvider;
        private readonly ITaskTypeProvider _typeProvider;
        private readonly GlossaryEntryQueries _vocabularyQueries;

        public GenerationTaskService(IOptions<RepetitionOptions> options, IDistractorProvider distractorProvider, ITaskTypeProvider typeProvider, GlossaryEntryQueries vocabularyQueries)
        {
            _options = options;
            _distractorProvider = distractorProvider;
            _typeProvider = typeProvider;
            _vocabularyQueries = vocabularyQueries;
        }

        public async Task<TaskObject> RestoreTask(GlossaryEntry entry, TaskType taskType) =>
            taskType switch
            {
                TaskType.Flashcard      => await CreateFlashcardTask(entry),
                TaskType.TextInput      => await CreateTextInputTask(entry),
                TaskType.SingleChoice   => await CreateSingleChoiceTask(entry),
                _ => throw new NotImplementedException(),
            };

        public async Task<TaskObject> GenerateTask(GlossaryEntry entry)
        {
            var taskType = entry.RepetitionState != null ?
                _typeProvider.GetType(entry.RepetitionState.EasinessFactor)
                : TaskType.Flashcard;

            var task = await RestoreTask(entry, taskType);
            return task;
        }

        private async Task<PartOfSpeech?> GetPartOfSpeechLabelAsync(GlossaryEntry entry)
        {
            bool hasAltPos = await _vocabularyQueries.HasAltPartOfSpeechAsync(entry.OwnerId, entry.Foreign, entry.PartOfSpeech);
            return hasAltPos == true ? entry.PartOfSpeech : null;
        }

        private async Task<FlashcardTaskObject> CreateFlashcardTask(GlossaryEntry entry)
        {
            string prompt = entry.Foreign;
            var fact = entry.Translations[0];

            var promptPos = await GetPartOfSpeechLabelAsync(entry);

            return new FlashcardTaskObject(prompt, promptPos, fact);
        }

        private async Task<TextInputTaskObject> CreateTextInputTask(GlossaryEntry entry)
        {
            string prompt = entry.Foreign;
            var expected = entry.Translations.ToArray();

            var promptPos = await GetPartOfSpeechLabelAsync(entry);

            return new TextInputTaskObject(prompt, promptPos, expected);
        }

        private async Task<SingleChoiceTaskObject> CreateSingleChoiceTask(GlossaryEntry entry)
        {
            string prompt = entry.Foreign;
            var expected = entry.Translations[0];

            var promptPos = await GetPartOfSpeechLabelAsync(entry);

            var distractors = await _distractorProvider.GetDistractorsAsync(true, entry, _options.Value.OptionsDistractorCount);
            distractors.Add(expected);

            var options = distractors.ToArray();

            return new SingleChoiceTaskObject(prompt, promptPos, options, expected);
        }
    }
}
