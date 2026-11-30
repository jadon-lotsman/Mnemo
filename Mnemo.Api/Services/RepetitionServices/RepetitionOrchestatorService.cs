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
        private readonly SchedulerService _schedulerService;
        private readonly GenerationTaskService _generationService;
        private readonly GlossaryEntryQueries _entryQueries;


        public RepetitionOrchestatorService(
            ILogger<RepetitionOrchestatorService> logger,
            IMapper mapper,
            IValidator<AcceptTaskRequest> acceptValidator,
            AppDbContext context,
            SchedulerService schedulerService,
            GenerationTaskService generationService,
            GlossaryEntryQueries entryQueries)
        {
            _logger = logger;
            _mapper = mapper;
            _acceptValidator = acceptValidator;
            _context = context;
            _schedulerService = schedulerService;
            _generationService = generationService;
            _entryQueries = entryQueries;
        }


        public async Task<RequestResult<List<TaskResponse>>> CreateTasksAsync(int userId)
        {
            var queue = await _schedulerService
                .GetEntriesQueueAsync(userId);

            if (!queue.IsSuccess)
                return RequestResult<List<TaskResponse>>.Failure(queue.ErrorCode ?? ErrorCode.EntryNotFound);


            var entries = queue.Value;
            var responses = new List<TaskResponse>();
            long timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

            foreach (var entry in entries)
            {
                var task = await _generationService.GenerateTask(entry);
                var taskResponse = _mapper.Map<TaskResponse>(task);

                var payload = new TaskPayload(Guid.NewGuid(), entry.Id, ((int)task.GetTaskType()), timestamp);
                taskResponse.Payload = payload;
                taskResponse.Signature = ToSignature(userId, payload);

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

            var validationResult = await _acceptValidator.ValidateAsync(request);
            if (!validationResult.IsValid)
            {
                var messages = string.Join("; ", validationResult.Errors.Select(e => e.ErrorMessage));
                _logger.LogWarning("AcceptTaskRequest (EntryId:{EntryId}) is not valid: {messages}", entry.Id, messages);
                return RequestResult<bool>.Failure(ErrorCode.InvalidData);
            }

            var hash = ToHashBytes(userId, request.Payload);

            if (!IsValidSignature(hash, request.Signature))
                return RequestResult<bool>.Failure(ErrorCode.InvalidData);


            var task = await _generationService.RestoreTask(entry, (TaskType)request.Payload.TaskTypeInt);

            //var similarity = _similarityService.Calc(task);
            //var quality = _qulityService(request.Metrics, similarity);

            return RequestResult<bool>.Success(true);
        }


        private byte[] ToHashBytes(int userId, TaskPayload payload)
        {
            string str = FormattableString.Invariant($"{userId}:{payload.Nonce}:{payload.EntryId}:{payload.TaskTypeInt}:{payload.Timestamp}");

            Console.WriteLine(str);

            byte[] keyBytes = Encoding.UTF8.GetBytes("SECRET_KEY");
            byte[] payloadBytes = Encoding.UTF8.GetBytes(str);

            byte[] hash = HMACSHA256.HashData(keyBytes, payloadBytes);
            Console.WriteLine(Convert.ToHexString(hash).ToLowerInvariant());
            Console.WriteLine();
            return hash;
        }

        private string ToSignature(int userId, TaskPayload payload)
        {
            var hashBytes = ToHashBytes(userId, payload);
            return Convert.ToHexString(hashBytes).ToLowerInvariant();
        }

        private bool IsValidSignature(byte[] expectedHash, string recievedHex)
        {
            if (string.IsNullOrWhiteSpace(recievedHex))
                return false;

            byte[] receivedHash;
            try
            {
                receivedHash = Convert.FromHexString(recievedHex);
            }
            catch (FormatException)
            {
                return false;
            }

            return CryptographicOperations.FixedTimeEquals(expectedHash, receivedHash);
        }
    }
}
