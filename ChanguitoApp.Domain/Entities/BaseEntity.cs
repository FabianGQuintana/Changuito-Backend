using System;

namespace ChanguitoApp.Domain.Entities
{
    public abstract class BaseEntity
    {
        // Unique identifier
        public Guid Id { get; private set; } = Guid.NewGuid();

        // Audit
        public DateTime CreatedAt { get; private set; } = DateTime.UtcNow;
        public string? CreatedBy { get; private set; }
        public DateTime? LastModifiedAt { get; private set; }
        public string? LastModifiedBy { get; private set; }

        // Soft delete
        public DateTime? DeletedAt { get; private set; }
        public bool IsDeleted => DeletedAt.HasValue;

        public void MarkAsModified(string? user)
        {
            LastModifiedAt = DateTime.UtcNow;
            LastModifiedBy = user;
        }

        public void MarkAsDeleted()
        {
            DeletedAt = DateTime.UtcNow;
        }
    }
}