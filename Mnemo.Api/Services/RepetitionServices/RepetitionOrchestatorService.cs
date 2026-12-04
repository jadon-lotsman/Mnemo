using AutoMapper;
using FluentValidation;
using Mnemo.Contracts.Entry;
using Mnemo.Contracts.Repetition;
using Mnemo.Contracts.Repetition.Requests;
using Mnemo.Entities;
using Mnemo.Infrastructure;
using Mnemo.Infrastructure.Queries;
using Mnemo.Infrastructure.RequestResults;
using Mnemo.Infrastructure.RequestResults.ErrorCodes;
using Mnemo.Services.RepetitionService.TaskObjects;
using Mnemo.Services.RepetitionService.TaskObjects.TaskTypes;
using Mnemo.Services.RepetitionServices;
using Mnemo.Services.RepetitionServices.TaskObjects;
using Mnemo.Services.SchedulerServices;
using System.Security.Cryptography;
using System.Security.Cryptography.Xml;
using System.Text;

namespace Mnemo.Services.RepetitionService
{
    public class RepetitionOrchestatorService
    {
        private readonly ILogger<RepetitionOrchestatorService> _logger;
        private readonly IMapper _mapper;
        private readonly IValidator<AcceptTaskRequest> _acceptValidator;
        private readonly AppDbContext _context;
        private readonly SignatureService _signatureService;
        private readonly SchedulerService _schedulerService;
        private readonly GenerationTaskService _generationService;
        private readonly GlossaryEntryQueries _entryQueries;


        public RepetitionOrchestatorService(
            ILogger<RepetitionOrchestatorService> logger,
            IMapper mapper,
            IValidator<AcceptTaskRequest> acceptValidator,
            AppDbContext context,
            SignatureService signatureService,
            SchedulerService schedulerService,
            GenerationTaskService generationService,
            GlossaryEntryQueries entryQueries)
        {
            _logger = logger;
            _mapper = mapper;
            _acceptValidator = acceptValidator;
            _context = context;
            _signatureService = signatureService;
            _schedulerService = schedulerService;
            _generationService = generationService;
            _entryQueries = entryQueries;
        }


        public async Task<RequestResult<List<TaskResponse>>> CreateTasksAsync(int userId)
        {
            var queuing = await _schedulerService
                .GetEntriesQueueAsync(userId);
    
            if (!queuing.IsSuccess || (queuing.Value == null || queuing.Value.Count == 0))
                return RequestResult<List<TaskResponse>>.Failure(queuing.ErrorCode ?? ErrorCode.EntryNotFound);


            var entries = queuing.Value;
            var responses = new List<TaskResponse>();
            long timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            foreach (var entry in entries)
            {
                var task = await _generationService.GenerateTask(entry);
                var taskResponse = _mapper.Map<TaskResponse>(task);

                var payload = new TaskPayload(Guid.NewGuid(), entry.Id, ((int)task.GetTaskType()), timestamp);
                taskResponse.Payload = payload;
                taskResponse.Signature = _signatureService.CreateSignature(userId, payload);

                responses.Add(taskResponse);
            }

            return RequestResult<List<TaskResponse>>.Success(responses);
        }

        public async Task<RequestResult<bool>> AcceptTaskAsync(int userId, AcceptTaskRequest request)
        {
            var entry = await _entryQueries.GetByIdAsync(userId, request.Payload.EntryId);
            if (entry == null)
            {
                return RequestResult<bool>.Failure(ErrorCode.EntryNotFound);
            }

            var validation = await _acceptValidator.ValidateAsync(request);
            if (!validation.IsValid)
            {
                var messages = string.Join("; ", validation.Errors.Select(e => e.ErrorMessage));
                _logger.LogWarning("{RequestTypeName} (EntryId:{EntryId}) is not valid: {messages}", request.GetType().Name, entry.Id, messages);
                return RequestResult<bool>.Failure(ErrorCode.InvalidData);
            }

            if (!_signatureService.IsValidSignature(userId, request.Payload, request.Signature))
                return RequestResult<bool>.Failure(ErrorCode.InvalidSignature);


            var task = await _generationService.RestoreTask(entry, (TaskType)request.Payload.TaskTypeInt);

            //var similarity = _similarityService.Calc(task);
            //var quality = _qulityService(request.Metrics, similarity);
            var quality = 4;

            await _schedulerService.CreateOrUpdateStateAsync(userId, entry.Id, quality);

            return RequestResult<bool>.Success(true);
        }
    }
}
