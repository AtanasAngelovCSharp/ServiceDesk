using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ServiceDesk.Data.Models;

namespace ServiceDesk.Data.Configurations;

public class RequestNoteConfiguration : IEntityTypeConfiguration<RequestNote>
{
    public void Configure(EntityTypeBuilder<RequestNote> builder)
    {
        // The notes belong to the request and are deleted together with it
        builder
            .HasOne(n => n.ServiceRequest)
            .WithMany(sr => sr.Notes)
            .HasForeignKey(n => n.ServiceRequestId)
            .OnDelete(DeleteBehavior.Cascade);

        // An account with notes cannot be deleted, so the history keeps its author.
        // A cascade here would also give SQL Server two delete paths to the same table.
        builder
            .HasOne(n => n.Author)
            .WithMany()
            .HasForeignKey(n => n.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
