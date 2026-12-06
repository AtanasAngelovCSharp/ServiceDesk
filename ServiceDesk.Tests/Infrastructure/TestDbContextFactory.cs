using Microsoft.EntityFrameworkCore;
using ServiceDesk.Data;

namespace ServiceDesk.Tests.Infrastructure;

public static class TestDbContextFactory
{
    // Every call gets its own empty in-memory database, so the tests never share data
    public static ApplicationDbContext Create()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new ApplicationDbContext(options);
    }
}
