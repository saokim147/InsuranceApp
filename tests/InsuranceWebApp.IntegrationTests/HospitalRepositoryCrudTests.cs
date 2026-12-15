using System.Text;
using InsuranceWebApp.Data;
using InsuranceWebApp.Repository;
using InsuranceWebApp.Services;
using Microsoft.EntityFrameworkCore;

namespace InsuranceWebApp.IntegrationTests;

[Collection(SqlServerCollection.Name)]
public class HospitalRepositoryCrudTests
{
    private readonly SqlServerFixture _fixture;

    public HospitalRepositoryCrudTests(SqlServerFixture fixture) => _fixture = fixture;

    // Unique per test so tests sharing one database never see each other's rows.
    private static string NewToken() => Guid.NewGuid().ToString("N");

    private static Hospital NewHospital(string token, bool isBlackList = false, int? cityId = null,
        int? districtId = null, int? wardId = null) => new()
    {
        HospitalName = $"Bệnh viện {token}",
        HospitalAddress = $"1 Đường {token}",
        PhoneNumber = "0900000000",
        IsPublicHospital = true,
        InPatient = true,
        OutPatient = true,
        Dental = false,
        IsBlackList = isBlackList,
        CityId = cityId,
        DistrictId = districtId,
        WardId = wardId,
        Latitude = 0,
        Longitude = 0,
    };

    private static HospitalFindCriterias ByName(string token, bool isBlackList = false) =>
        new() { HospitalName = token, IsBlackList = isBlackList };

    [Fact]
    public async Task Insert_PersistsHospitalAndAssignsId()
    {
        var token = NewToken();
        await using var context = _fixture.CreateContext();
        var repository = _fixture.CreateRepository(context);
        var hospital = NewHospital(token);

        await repository.InsertAsync(hospital);

        Assert.True(hospital.HospitalId > 0);
        await using var verify = _fixture.CreateContext();
        var stored = await verify.Hospitals.FindAsync(hospital.HospitalId);
        Assert.NotNull(stored);
        Assert.Equal($"Bệnh viện {token}", stored!.HospitalName);
        Assert.Equal("0900000000", stored.PhoneNumber);
    }

    [Fact]
    public async Task GetById_ReturnsHospital_WhenItExists()
    {
        var token = NewToken();
        await using var context = _fixture.CreateContext();
        var repository = _fixture.CreateRepository(context);
        var hospital = NewHospital(token);
        await repository.InsertAsync(hospital);

        var found = await repository.GetHospitalByIdAsync(hospital.HospitalId);

        Assert.Equal(hospital.HospitalId, found.HospitalId);
        Assert.Equal(hospital.HospitalName, found.HospitalName);
    }

    [Fact]
    public async Task GetById_ReturnsNullObject_WhenMissing()
    {
        await using var context = _fixture.CreateContext();
        var repository = _fixture.CreateRepository(context);

        var found = await repository.GetHospitalByIdAsync(int.MaxValue);

        // Documented quirk: a missing id yields an empty Hospital, not null.
        Assert.NotNull(found);
        Assert.Equal(0, found.HospitalId);
    }

    [Fact]
    public async Task Find_FiltersByNameAndBlacklistFlag_AccentInsensitive()
    {
        var token = NewToken();
        await using var context = _fixture.CreateContext();
        var repository = _fixture.CreateRepository(context);
        await repository.InsertAsync(NewHospital(token));
        await repository.InsertAsync(NewHospital(NewToken(), isBlackList: true));

        var covered = await repository.FindAsync(new PagingCriteria(), ByName(token), HospitalSortBy.Default);
        var blacklisted = await repository.FindAsync(new PagingCriteria(), ByName(token, isBlackList: true), HospitalSortBy.Default);
        // "Benh vien" (no diacritics) must match "Bệnh viện" via SQL_LATIN1_GENERAL_CP1_CI_AI.
        var accentless = await repository.FindAsync(new PagingCriteria(),
            new HospitalFindCriterias { HospitalName = $"Benh vien {token}" }, HospitalSortBy.Default);

        Assert.Equal(1, covered.TotalCount);
        Assert.Equal(0, blacklisted.TotalCount);
        Assert.Equal(1, accentless.TotalCount);
    }

    [Fact]
    public async Task Find_Paginates()
    {
        var token = NewToken();
        await using var context = _fixture.CreateContext();
        var repository = _fixture.CreateRepository(context);
        for (var i = 0; i < 7; i++)
        {
            var hospital = NewHospital(token);
            hospital.HospitalName = $"Bệnh viện {token} {i}";
            await repository.InsertAsync(hospital);
        }

        var page1 = await repository.FindAsync(new PagingCriteria { PageNumber = 1, PageSize = 5 }, ByName(token), HospitalSortBy.NameAscending);
        var page2 = await repository.FindAsync(new PagingCriteria { PageNumber = 2, PageSize = 5 }, ByName(token), HospitalSortBy.NameAscending);

        Assert.Equal(7, page1.TotalCount);
        Assert.Equal(5, page1.Items.Count);
        Assert.Equal(2, page2.Items.Count);
        Assert.True(page1.HasNextPage);
        Assert.False(page2.HasNextPage);
    }

    [Fact]
    public async Task Update_PersistsChangedFields()
    {
        var token = NewToken();
        await using var context = _fixture.CreateContext();
        var repository = _fixture.CreateRepository(context);
        var hospital = NewHospital(token);
        await repository.InsertAsync(hospital);

        var tracked = await repository.GetHospitalByIdAsync(hospital.HospitalId);
        tracked.HospitalName = $"Updated {token}";
        tracked.PhoneNumber = "0911111111";
        tracked.IsBlackList = true;
        await repository.UpdateAsync();

        await using var verify = _fixture.CreateContext();
        var stored = await verify.Hospitals.FindAsync(hospital.HospitalId);
        Assert.Equal($"Updated {token}", stored!.HospitalName);
        Assert.Equal("0911111111", stored.PhoneNumber);
        Assert.True(stored.IsBlackList);
    }

    [Fact]
    public async Task Delete_RemovesHospital()
    {
        await using var context = _fixture.CreateContext();
        var repository = _fixture.CreateRepository(context);
        var hospital = NewHospital(NewToken());
        await repository.InsertAsync(hospital);

        await repository.DeleteAsync(hospital.HospitalId);

        await using var verify = _fixture.CreateContext();
        Assert.Null(await verify.Hospitals.FindAsync(hospital.HospitalId));
    }

    [Fact]
    public async Task Delete_MissingId_DoesNotThrow()
    {
        await using var context = _fixture.CreateContext();
        var repository = _fixture.CreateRepository(context);

        await repository.DeleteAsync(int.MaxValue);
    }

    [Fact]
    public async Task BulkDelete_RemovesOnlySelectedHospitals()
    {
        var token = NewToken();
        await using var context = _fixture.CreateContext();
        var repository = _fixture.CreateRepository(context);
        var first = NewHospital(token);
        var second = NewHospital(token);
        var kept = NewHospital(token);
        await repository.InsertAsync(first);
        await repository.InsertAsync(second);
        await repository.InsertAsync(kept);

        var deleted = await repository.BulkDeleteAsync([first.HospitalId, second.HospitalId]);

        Assert.Equal(2, deleted);
        await using var verify = _fixture.CreateContext();
        Assert.Null(await verify.Hospitals.FindAsync(first.HospitalId));
        Assert.Null(await verify.Hospitals.FindAsync(second.HospitalId));
        Assert.NotNull(await verify.Hospitals.FindAsync(kept.HospitalId));
    }

    [Fact]
    public async Task BulkInsert_PersistsAllHospitalsWithColumnMapping()
    {
        var token = NewToken();
        var hospitals = new List<Hospital>();
        for (var i = 0; i < 3; i++)
        {
            var hospital = NewHospital(token);
            hospital.HospitalName = $"Bệnh viện {token} {i}";
            hospital.HospitalNameEn = $"Hospital {token} {i}";
            hospital.PhoneNumber = i == 0 ? null : "0900000000";
            hospitals.Add(hospital);
        }
        await using var context = _fixture.CreateContext();
        var repository = _fixture.CreateRepository(context);

        await repository.BulkInsertAsync(hospitals);

        await using var verify = _fixture.CreateContext();
        var stored = await verify.Hospitals
            .Where(h => h.HospitalName.Contains(token))
            .ToListAsync();
        Assert.Equal(3, stored.Count);
        // identity columns are assigned by SQL Server, not the import
        Assert.All(stored, h => Assert.True(h.HospitalId > 0));
        Assert.Contains(stored, h => h.PhoneNumber == null);
        Assert.Contains(stored, h => h.HospitalNameEn == $"Hospital {token} 1");
    }

    [Fact]
    public async Task CsvUpload_ThenBulkInsert_PersistsParsedRows()
    {
        var token = NewToken();
        var csv = "HospitalName,HospitalAddress,PhoneNumber,IsPublicHospital,InPatient,OutPatient,Dental,HospitalNameEn,Note\n"
            + $"Bệnh viện {token} A,1 Lê Lợi,0900000000,x,,true,no,Hospital A,Ghi chú\n"
            + $"Bệnh viện {token} B,2 Trần Hưng Đạo,,,,,,,,\n";
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(csv));
        var processor = new FileProcessorFactory([new CsvFileProcessor(), new ExcelFileProcessor()])
            .GetProcessor(".csv");

        var hospitals = await processor.ProcessFileAsync(stream, isBlackList: true);
        await using var context = _fixture.CreateContext();
        var repository = _fixture.CreateRepository(context);
        await repository.BulkInsertAsync(hospitals);

        Assert.Equal(2, hospitals.Count);
        await using var verify = _fixture.CreateContext();
        var stored = await verify.Hospitals
            .Where(h => h.HospitalName.Contains(token))
            .OrderBy(h => h.HospitalName)
            .ToListAsync();
        Assert.Equal(2, stored.Count);
        Assert.All(stored, h => Assert.True(h.HospitalId > 0));
        Assert.All(stored, h => Assert.True(h.IsBlackList));
        Assert.Equal("0900000000", stored[0].PhoneNumber);
        Assert.True(stored[0].IsPublicHospital);
        Assert.True(stored[0].OutPatient);
        Assert.False(stored[0].Dental);
        Assert.Equal("Hospital A", stored[0].HospitalNameEn);
        Assert.Equal("Ghi chú", stored[0].Note);
        Assert.Null(stored[1].PhoneNumber);
        Assert.False(stored[1].IsPublicHospital);
    }

    [Fact]
    public async Task LocationLookups_ReturnLocalizedNames()
    {
        var token = NewToken();
        var (city, district, ward) = await _fixture.SeedLocationAsync(token);
        await using var context = _fixture.CreateContext();
        var repository = _fixture.CreateRepository(context);
        await repository.InsertAsync(NewHospital(token, cityId: city.CityId, districtId: district.DistrictId, wardId: ward.WardId));

        var cityVi = await repository.GetCityByIdAsync(city.CityId, "vi");
        var cityEn = await repository.GetCityByIdAsync(city.CityId, "en");
        var districts = await repository.FindDistrictsAsync(string.Empty, token, "vi");
        var wards = await repository.FindWardsAsync(string.Empty, token, "en");

        Assert.Equal($"Thành phố {token}", cityVi!.CityName);
        Assert.Equal($"City {token}", cityEn!.CityName);
        Assert.Single(districts);
        Assert.Single(wards);
    }
}
