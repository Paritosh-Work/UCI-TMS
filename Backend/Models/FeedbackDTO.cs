namespace UCITMS.Models
{
    public class FeedbackDTO
    {
        public int? LogId { get; set; }
        public DateTime? RequestDate { get; set; }
        public DateTime? EndDate { get; set; }
        public string? Name { get; set; }
        public string? SenderEmail { get; set; }
        public string Title { get; set; }
        public string Description { get; set; }
        public string Priority { get; set; }
        public string RequestType { get; set; }
    }
}
