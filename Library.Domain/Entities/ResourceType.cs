using Library.Domain.Constants;

namespace Library.Domain.Entities;

public class ResourceType
{
    public int ResourceTypeId { get; set; }
    public string TypeName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<Resource> Resources { get; set; } = new List<Resource>();
}
