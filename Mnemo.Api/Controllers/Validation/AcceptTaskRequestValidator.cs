using FluentValidation;
using Mnemo.Contracts.Repetition.Requests;
using Mnemo.Services.RepetitionService.TaskObjects.TaskTypes;

namespace Mnemo.Controllers.Validation
{
    public class AcceptTaskRequestValidator : AbstractValidator<AcceptTaskRequest>
    {
        public AcceptTaskRequestValidator()
        {
            RuleFor(x => x.Signature)
                .NotEmpty()
                .WithMessage("Signature is required");

            RuleFor(x => x.Payload.Nonce)
                .NotEmpty()
                .WithMessage("Nonce cannot be empty");

            RuleFor(x => x.Payload.EntryId)
                .NotEmpty()
                .WithMessage("EntryId cannot be empty");

            RuleFor(x => x.Payload.Timestamp)
                .GreaterThan(0)
                .WithMessage("Timestamp must be a positive value");

            RuleFor(x => x)
                .Must(HasMatchingTaskType)
                .WithMessage("Request type does not match the task type specified in the payload");

            RuleFor(x => x).SetInheritanceValidator(v =>
            {
                v.Add(new AcceptFlashcardTaskRequestValidator());
                v.Add(new AcceptTextInputTaskRequestValidator());
                v.Add(new AcceptSingleChoiceTaskRequestValidator());
            });
        }

        private static bool HasMatchingTaskType(AcceptTaskRequest request) =>
            request switch
            {
                AcceptFlashcardTaskRequest      => request.Payload.TaskTypeInt == (int)TaskType.Flashcard,
                AcceptTextInputTaskRequest      => request.Payload.TaskTypeInt == (int)TaskType.TextInput,
                AcceptSingleChoiceTaskRequest   => request.Payload.TaskTypeInt == (int)TaskType.SingleChoice,
                _ => false
            };
    }

    public class AcceptFlashcardTaskRequestValidator : AbstractValidator<AcceptFlashcardTaskRequest>
    {
        public AcceptFlashcardTaskRequestValidator()
        {
            RuleFor(x => x.QualityRate)
                .InclusiveBetween(0, 5)
                .WithMessage("QualityRate must be between 0 and 5");
        }
    }

    public class AcceptTextInputTaskRequestValidator : AbstractValidator<AcceptTextInputTaskRequest>
    {
        public AcceptTextInputTaskRequestValidator()
        {
            RuleFor(x => x.TextInput)
                .NotEmpty()
                .WithMessage("TextInput cannot be empty");
        }
    }

    public class AcceptSingleChoiceTaskRequestValidator : AbstractValidator<AcceptSingleChoiceTaskRequest>
    {
        public AcceptSingleChoiceTaskRequestValidator()
        {
            RuleFor(x => x.OptionIndex)
                .GreaterThanOrEqualTo(0)
                .WithMessage("OptionIndex must be greater than or equal to 0");
        }
    }
}
