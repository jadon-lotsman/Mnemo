using AutoMapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Mnemo.Contracts.Repetition;
using Mnemo.Contracts.Repetition.Requests;
using Mnemo.Entities;
using Mnemo.Infrastructure.Queries;
using Mnemo.Infrastructure.RequestResults;
using Mnemo.Infrastructure.RequestResults.ErrorCodes;
using Mnemo.Services.EntityManagementServices;
using Mnemo.Services.RepetitionService;
using System.Security.Claims;

namespace Mnemo.Controllers
{
    [ApiController]
    [Authorize]
    [Route("api/repetition")]
    public class RepetitionController : ControllerBase
    {
        private readonly IMapper _mapper;
        private readonly RepetitionOrchestatorService _repetitionService;


        public RepetitionController(IMapper mapper, RepetitionOrchestatorService repetitionService)
        {
            _mapper = mapper;
            _repetitionService = repetitionService;
        }

        private int UserId => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier));



        [HttpPost]
        public async Task<IActionResult> GenerateTasks()
        {
            var result = await _repetitionService.CreateTasksAsync(UserId);
            return result.ToActionResult();
        }

        [HttpDelete]
        public async Task<IActionResult> AcceptTask([FromBody] AcceptTaskRequest request)
        {
            var result = await _repetitionService.AcceptTaskAsync(UserId, request);
            return result.ToActionResult();
        }
    }
}
