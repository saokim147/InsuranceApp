using InsuranceWebApp.Data;
using InsuranceWebApp.Repository;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

using Testcontainers.MsSql;

namespace InsuranceWebApp.IntegrationTests;

/// <summary>
/// Provides a throwaway SQL Server database for the test run.
/// By default a SQL Server container is started with Testcontainers (Docker must be running).
/// Set TEST_CONNECTION_STRING to use an existing server instead (no container is started).
/// HospitalRepository depends on SQL Server features (collation, ExecuteDelete, SqlBulkCopy),
/// so an in-memory/SQLite provider is not a valid substitute.
/// </summary>
public sealed class SqlServerFixture : IAsyncLifetime
{
    public const string ConnectionStringVariable = "TEST_CONNECTION_STRING";

    private MsSqlContainer? _container;
    private string _connectionString = string.Empty;

    public async Task InitializeAsync()
    {
        var baseConnection = Environment.GetEnvironmentVariable(ConnectionStringVariable);
        if (string.IsNullOrWhiteSpace(baseConnection))
        {
            _container = new MsSqlBuilder()
                .WithImage("mcr.microsoft.com/mssql/server:2022-latest")
                .Build();
            await _container.StartAsync();
            baseConnection = _container.GetConnectionString();
        }

        var builder = new SqlConnectionStringBuilder(baseConnection)
        {
            InitialCatalog = $"InsuranceTests_{Guid.NewGuid():N}"
        };
        _connectionString = builder.ConnectionString;

        await using var context = CreateContext();
        await context.Database.EnsureCreatedAsync();
    }

    public async Task DisposeAsync()
    {
        if (_container is not null)
        {
            await _container.DisposeAsync();
            return;
        }

        await using var context = CreateContext();
        await context.Database.EnsureDeletedAsync();
    }

    public HospitalDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<HospitalDbContext>()
            .UseSqlServer(_connectionString)
            .Options);

    public HospitalRepository CreateRepository(HospitalDbContext context) => new(context);

    public LocationRepository CreateLocationRepository(HospitalDbContext context) => new(context);

    /// <summary>Inserts a City -> District -> Ward chain and returns it.</summary>
    public async Task<(City City, District District, Ward Ward)> SeedLocationAsync(string token)
    {
        await using var context = CreateContext();
        var city = new City { CityName = $"Thành phố {token}", CityNameEn = $"City {token}" };
        var district = new District { DistrictName = $"Quận {token}", DistrictNameEn = $"District {token}", City = city };
        var ward = new Ward { WardName = $"Phường {token}", WardNameEn = $"Ward {token}", District = district };
        context.Wards.Add(ward);
        await context.SaveChangesAsync();
        return (city, district, ward);
    }
}

[CollectionDefinition(Name)]
public class SqlServerCollection : ICollectionFixture<SqlServerFixture>
{
    public const string Name = "SqlServer";
}
