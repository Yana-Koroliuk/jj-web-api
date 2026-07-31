namespace JAM.Domain.Entities;

public class Journal
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid UserId { get; set; }
}
