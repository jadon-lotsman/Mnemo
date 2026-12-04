using Mnemo.Services.RepetitionService.TaskObjects.TaskTypes;

namespace Mnemo.Entities
{
    public class RepetitionLog
    {
        public int Id { get; set; }
        public Guid EntryId { get; set; }
        public Guid TaskNonce { get; set; }
        public TaskType TaskType { get; set; }
        public int QualityRate { get; set; }


        public int OwnerId { get; set; }
        public User Owner { get; set; }



        public RepetitionLog()
        {

        }
    }
}
