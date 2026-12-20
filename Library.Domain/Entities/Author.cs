using Library.Domain.Constants;

namespace Library.Domain.Entities;

public class Author
{
    public int AuthorId { get; set; }
    public string FullName { get; set; } = string.Empty;

    public ICollection<ResourceAuthor> ResourceAuthors { get; set; } = new List<ResourceAuthor>();
}
