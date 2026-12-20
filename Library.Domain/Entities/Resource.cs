using Library.Domain.Constants;

namespace Library.Domain.Entities;

public class Resource
{
    public int ResourceId { get; set; }
    public string Title { get; set; } = string.Empty;
    public int ResourceTypeId { get; set; }
    public int SubjectCategoryId { get; set; }
    public int PublicationYear { get; set; }
    public string? Publisher { get; set; }
    public string? IsbnIssn { get; set; }
    public string? ShelfLocation { get; set; }
    public string? CoverImagePath { get; set; }
    public string Status { get; set; } = DomainConstants.ResourceStatuses.Active;
    public DateTime? ArchivedAt { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }

    public ResourceType ResourceType { get; set; } = null!;
    public SubjectCategory SubjectCategory { get; set; } = null!;
    public ICollection<ResourceAuthor> ResourceAuthors { get; set; } = new List<ResourceAuthor>();
    public ICollection<Copy> Copies { get; set; } = new List<Copy>();
    public ICollection<Reservation> Reservations { get; set; } = new List<Reservation>();
}
