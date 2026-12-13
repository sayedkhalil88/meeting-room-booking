using Mapster;
using MapsterMapper;
using MeetingRoomBooking.Api.Data;
using MeetingRoomBooking.Api.DTOs;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace MeetingRoomBooking.Tests.Helpers;

public sealed class TestDbContextScope : IDisposable
{
    private readonly SqliteConnection _connection;

    public AppDbContext DbContext { get; }
    public IMapper Mapper { get; }

    private TestDbContextScope(SqliteConnection connection, AppDbContext dbContext, IMapper mapper)
    {
        _connection = connection;
        DbContext = dbContext;
        Mapper = mapper;
    }

    public static TestDbContextScope Create(bool seedRooms = true)
    {
        var connection = new SqliteConnection("DataSource=:memory:");
        connection.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(connection)
            .Options;

        var dbContext = new AppDbContext(options);
        dbContext.Database.EnsureCreated();

        if (seedRooms)
        {
            DbInitializer.Seed(dbContext);
        }

        var config = new TypeAdapterConfig();
        MappingConfig.RegisterMappings(config);
        var mapper = new Mapper(config);

        return new TestDbContextScope(connection, dbContext, mapper);
    }

    public void Dispose()
    {
        DbContext.Dispose();
        _connection.Dispose();
    }
}
