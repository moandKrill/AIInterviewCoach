namespace AIInterviewCoach.Models
{
    public class InterviewState
    {
        public bool IsActive { get; set; }
        public string Position { get; set; } = string.Empty;
        public int QuestionsCount { get; set; }
        public DateTime StartTime { get; set; }
        public List<(string Role, string Content)> DialogHistory { get; set; } = new();
    }
}
