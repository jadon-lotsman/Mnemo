namespace Mnemo.Entities
{
    public class User
    {
        public int Id { get; set; }
        public string Username { get; set; }
        public DateTime RegisteredAt { get; set; }


        public List<Glossary> Glossaries { get; set; } = [];
        public List<RepetitionLog> RepetitionLogs { get; set; } = [];


        public User()
        {
            RegisteredAt = DateTime.UtcNow;
        }
    }
}
