using System;

namespace ChanguitoApp.Domain.Entities
{
    public abstract class BaseEntity
    {
        // Unique identifier
        public Guid Id { get;  set; } = Guid.NewGuid();

        #region Audit
        public DateTime CreatedAt { get;  set; } = DateTime.UtcNow;
        public string? CreatedBy { get;  set; }
        public DateTime? LastModifiedAt { get;  set; }
        public string? LastModifiedBy { get;  set; }

        #endregion

        #region SoftDelete
        public DateTime? DeletedAt { get;  set; }
        public bool IsDeleted => DeletedAt.HasValue;

        #endregion

        public void MarkAsModified(string? user)
        {
            LastModifiedAt = DateTime.UtcNow;
            LastModifiedBy = user;
        }

        public void MarkAsDeleted()
        {
            DeletedAt = DateTime.UtcNow;
        }

        public void Restore()
        {
            DeletedAt = null;
        }
    }
}