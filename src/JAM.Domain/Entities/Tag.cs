namespace JAM.Domain.Entities;

public class Tag
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public Guid UserId { get; set; }
}
