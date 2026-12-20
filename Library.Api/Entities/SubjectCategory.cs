namespace Library.Api.Entities;

public class SubjectCategory
{
    public int SubjectCategoryId { get; set; }
    public string SubjectName { get; set; } = string.Empty;
    public bool IsActive { get; set; } = true;

    public ICollection<Resource> Resources { get; set; } = new List<Resource>();
}
