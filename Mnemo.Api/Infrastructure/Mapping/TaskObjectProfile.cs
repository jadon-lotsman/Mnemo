using AutoMapper;
using Mnemo.Contracts.Repetition;
using Mnemo.Entities;
using Mnemo.Services.RepetitionService.TaskObjects;

namespace Mnemo.Infrastructure.Mapping
{
    public class TaskObjectProfile : Profile
    {
        public TaskObjectProfile()
        {
            CreateMap<TaskObject, TaskResponse>()
                .Include<FlashcardTaskObject, FlashcardTaskResponse>()
                .Include<TextInputTaskObject, TextInputTaskResponse>()
                .Include<SingleChoiceTaskObject, SingleChoiceTaskResponse>()
                .ForMember(dest => dest.PromptPos, opt => opt.MapFrom(src => src.PromptPos.HasValue ? src.PromptPos.Value.ToString().ToLower() : null)); ;

            CreateMap<FlashcardTaskObject, FlashcardTaskResponse>();
            CreateMap<TextInputTaskObject, TextInputTaskResponse>();
            CreateMap<SingleChoiceTaskObject, SingleChoiceTaskResponse>();
        }
    }
}
