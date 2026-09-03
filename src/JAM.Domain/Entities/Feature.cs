using JAM.Domain.Entities.Abstractions;

namespace JAM.Domain.Entities;
public class Feature : AuditableEntity
{
    public int Id { get; set; }
    public string Name { get; set; } = String.Empty;
}
