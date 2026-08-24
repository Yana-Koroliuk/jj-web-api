namespace JAM.Application.DTOs;

public class JournalItemDto
{
    public int Id { get; set; }
    public int JournalId { get; set; }
    public string Content { get; set; } = string.Empty;
    public int? Mood { get; set; }
    public List<int>? TagIds { get; set; }
    public DateTime CreatedOn { get; set; }
    public string CreatedBy { get; set; } = string.Empty; 
    public DateTime? ModifiedOn { get; set; }
    public string? ModifiedBy { get; set; }
}
