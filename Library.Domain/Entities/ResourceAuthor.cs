using Library.Domain.Constants;

namespace Library.Domain.Entities;

public class ResourceAuthor
{
    public int ResourceAuthorId { get; set; }
    public int ResourceId { get; set; }
    public int AuthorId { get; set; }
    public byte AuthorOrder { get; set; } = 1;

    public Resource Resource { get; set; } = null!;
    public Author Author { get; set; } = null!;
}
