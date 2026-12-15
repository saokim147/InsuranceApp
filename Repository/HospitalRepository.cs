using System.Data;

using InsuranceWebApp.Data;
using InsuranceWebApp.Helper;
using InsuranceWebApp.Models;

using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace InsuranceWebApp.Repository;

public class HospitalRepository : IHospitalRepository
{
    private readonly HospitalDbContext _context;

    public HospitalRepository(HospitalDbContext context)
    {
        _context = context;
    }
    public async Task InsertAsync(Hospital hospital)
    {
        await _context.Hospitals.AddAsync(hospital);
        await _context.SaveChangesAsync();
    }
    /// <summary>
    /// Bulk-inserts entities via SqlBulkCopy. Column names come from the EF model so the
    /// UPPER_SNAKE_CASE database columns are mapped correctly; store-generated columns
    /// (the HOSPITAL_ID identity) are left to SQL Server. Errors propagate to the caller.
    /// </summary>
    private static async Task BulkInsertAsync<T>(DbContext context, IList<T> list) where T : class
    {
        if (list.Count == 0)
        {
            return;
        }

        var entityType = context.Model.FindEntityType(typeof(T))
            ?? throw new InvalidOperationException($"{typeof(T).Name} is not part of the EF model.");
        var table = StoreObjectIdentifier.Create(entityType, StoreObjectType.Table)
            ?? throw new InvalidOperationException($"{typeof(T).Name} is not mapped to a table.");
        var schema = entityType.GetSchema() ?? "dbo";

        var columns = entityType.GetProperties()
            .Where(p => p.ValueGenerated == ValueGenerated.Never)
            .Select(p => (Property: p, Column: p.GetColumnName(table)
                ?? throw new InvalidOperationException($"No column name mapped for {p.Name}.")))
            .ToArray();

        var dataTable = new DataTable();
        foreach (var (property, column) in columns)
        {
            dataTable.Columns.Add(column, Nullable.GetUnderlyingType(property.ClrType) ?? property.ClrType);
        }
        foreach (var item in list)
        {
            var values = new object?[columns.Length];
            for (var i = 0; i < columns.Length; i++)
            {
                var value = columns[i].Property.PropertyInfo?.GetValue(item);
                values[i] = value is null ? DBNull.Value : value;
            }
            dataTable.Rows.Add(values);
        }

        var connection = context.Database.GetDbConnection();
        var openedConnection = connection.State != ConnectionState.Open;
        if (openedConnection)
        {
            await context.Database.OpenConnectionAsync();
        }
        try
        {
            using var bulkCopy = new SqlBulkCopy((SqlConnection)connection)
            {
                BatchSize = list.Count,
                DestinationTableName = $"{schema}.{table.Name}"
            };
            foreach (var (_, column) in columns)
            {
                bulkCopy.ColumnMappings.Add(column, column);
            }
            await bulkCopy.WriteToServerAsync(dataTable);
        }
        finally
        {
            if (openedConnection)
            {
                await context.Database.CloseConnectionAsync();
            }
        }
    }

    public async Task BulkInsertAsync(List<Hospital> hospitals)
    {
        await BulkInsertAsync(_context, hospitals);
    }


    public async Task<List<HospitalDTO>> GetHospitalListAsync(string lang) => await _context.Hospitals.Select(h => h.ToHospitalDTO(lang)).ToListAsync();
    public async Task<Hospital> GetHospitalByIdAsync(int id)
    {
        var hospital = await _context.Hospitals.FindAsync(id);
        return hospital ?? new Hospital();
    }
    public async Task<List<FileResponseDTO>> GetFileResponseDTOAsync(bool isBlackList = false, string lang = "vi", string cityName = "")
    {
        var hospitals = _context.Hospitals.AsQueryable();
        if (!string.IsNullOrEmpty(cityName))
        {
            hospitals = hospitals.Include(h => h.City)
                                 .Where(h => h.City != null &&
                                             EF.Functions.Collate(h.City.CityName, "SQL_LATIN1_GENERAL_CP1_CI_AI")
                                             .Contains(cityName));
        }
        hospitals = hospitals.Where(h => h.IsBlackList == isBlackList);

        return await hospitals
            .Include(h => h.City)
            .Include(h => h.District)
            .Include(h => h.Ward)
            .Select(h => new FileResponseDTO(
                lang == "en" ? h.HospitalNameEn ?? h.HospitalName : h.HospitalName,
                lang == "en" ? h.HospitalAddressEn ?? h.HospitalAddress : h.HospitalAddress,
                h.PhoneNumber,
                lang == "en" ? h.BillingTimeEn ?? h.BillingTime : h.BillingTime,
                lang == "en" ? h.InsuranceAndDirectBillingEn ?? h.InsuranceAndDirectBilling : h.InsuranceAndDirectBilling,
                lang == "en" ? h.NoteEn ?? h.Note : h.Note,
                h.City != null ? (lang == "en" ? h.City.CityNameEn ?? h.City.CityName : h.City.CityName) : null,
                h.District != null ? (lang == "en" ? h.District.DistrictNameEn ?? h.District.DistrictName : h.District.DistrictName) : null,
                h.Ward != null ? (lang == "en" ? h.Ward.WardNameEn ?? h.Ward.WardName : h.Ward.WardName) : null,
                h.IsPublicHospital,
                h.InPatient,
                h.OutPatient,
                h.Dental
            ))
            .ToListAsync();
    }


    public async Task<PagedList<Hospital>> GetPagedListAsync(PagingCriteria pagingCreterias, HospitalSortBy sortBy = HospitalSortBy.NameAscending)
    {
        var hospitals = _context.Hospitals.AsQueryable();
        return await PagedList<Hospital>.CreateAsync(hospitals, pagingCreterias.PageNumber, pagingCreterias.PageSize);
    }

    public async Task<List<string>> FindHospitalNameAsync(HospitalFindCriterias hospitalCreterias)
    {
        var hospitals = _context.Hospitals.AsQueryable();
        var hospitalNameList = new List<string>();
        if (!string.IsNullOrEmpty(hospitalCreterias.HospitalName))
        {
            hospitals = hospitals.Where(h => EF.Functions.Collate(h.HospitalName, "SQL_LATIN1_GENERAL_CP1_CI_AI")
                            .Contains(hospitalCreterias.HospitalName));
        }

        if (!string.IsNullOrEmpty(hospitalCreterias.CityName))
        {
            hospitals = hospitals.Include(h => h.City)
                                 .Where(h => h.City != null &&
                                             EF.Functions.Collate(h.City.CityName, "SQL_LATIN1_GENERAL_CP1_CI_AI")
                                             .Contains(hospitalCreterias.CityName));
        }
        if (!string.IsNullOrEmpty(hospitalCreterias.DistrictName))
        {
            hospitals = hospitals.Include(h => h.District)
                                 .Where(h => h.District != null &&
                                             EF.Functions.Collate(h.District.DistrictName, "SQL_LATIN1_GENERAL_CP1_CI_AI")
                                             .Contains(hospitalCreterias.DistrictName));
        }
        if (!string.IsNullOrEmpty(hospitalCreterias.WardName))
        {
            hospitals = hospitals.Include(h => h.Ward)
                                 .Where(h => h.Ward != null &&
                                     EF.Functions.Collate(h.Ward.WardName, "SQL_LATIN1_GENERAL_CP1_CI_AI")
                                     .Contains(hospitalCreterias.WardName));
        }
        if (hospitalCreterias.IsPublicHospital.HasValue)
        {
            hospitals = hospitals.Where(h => h.IsPublicHospital == hospitalCreterias.IsPublicHospital);
        }
        if (hospitalCreterias.InPatient.HasValue)
        {
            hospitals = hospitals.Where(h => h.InPatient == hospitalCreterias.InPatient);
        }
        if (hospitalCreterias.OutPatient.HasValue)
        {
            hospitals = hospitals.Where(h => h.OutPatient == hospitalCreterias.OutPatient);
        }
        if (hospitalCreterias.Dental.HasValue)
        {
            hospitals = hospitals.Where(h => h.Dental == hospitalCreterias.Dental);
        }
        hospitals = hospitals.Where(h => h.IsBlackList == hospitalCreterias.IsBlackList);
        if (hospitalCreterias.Language == "vi")
        {
            hospitalNameList = await hospitals.Select(h => h.HospitalName).ToListAsync();
        }
        else
        {
            // fall back to vietnamese if english is not available
            hospitalNameList = await hospitals.Select(h => h.HospitalNameEn ?? h.HospitalName).ToListAsync();
        }
        return hospitalNameList;
    }

    public async Task<PagedList<HospitalViewModel>> FindAsync(
            PagingCriteria pagingCreterias,
            HospitalFindCriterias hospitalCreterias,
            HospitalSortBy sortBy = HospitalSortBy.Default)
    {
        var hospitals = _context.Hospitals.AsQueryable();
        if (!string.IsNullOrEmpty(hospitalCreterias.HospitalName))
        {
            hospitals = hospitals.Where(h => EF.Functions.Collate(h.HospitalName, "SQL_LATIN1_GENERAL_CP1_CI_AI")
                            .Contains(hospitalCreterias.HospitalName));
        }
        if (!string.IsNullOrEmpty(hospitalCreterias.CityName))
        {
            hospitals = hospitals.Include(h => h.City)
                                 .Where(h => h.City != null &&
                                             EF.Functions.Collate(h.City.CityName, "SQL_LATIN1_GENERAL_CP1_CI_AI")
                                             .Contains(hospitalCreterias.CityName));
        }
        if (!string.IsNullOrEmpty(hospitalCreterias.DistrictName))
        {
            hospitals = hospitals.Include(h => h.District)
                                 .Where(h => h.District != null &&
                                             EF.Functions.Collate(h.District.DistrictName, "SQL_LATIN1_GENERAL_CP1_CI_AI")
                                             .Contains(hospitalCreterias.DistrictName));
        }
        if (!string.IsNullOrEmpty(hospitalCreterias.WardName))
        {
            hospitals = hospitals.Include(h => h.Ward)
                                 .Where(h => h.Ward != null &&
                                     EF.Functions.Collate(h.Ward.WardName, "SQL_LATIN1_GENERAL_CP1_CI_AI")
                                     .Contains(hospitalCreterias.WardName));
        }
        if (hospitalCreterias.IsPublicHospital.HasValue)
        {
            hospitals = hospitals.Where(h => h.IsPublicHospital == hospitalCreterias.IsPublicHospital);
        }
        if (hospitalCreterias.InPatient.HasValue)
        {
            hospitals = hospitals.Where(h => h.InPatient == hospitalCreterias.InPatient);
        }
        if (hospitalCreterias.OutPatient.HasValue)
        {
            hospitals = hospitals.Where(h => h.OutPatient == hospitalCreterias.OutPatient);
        }
        if (hospitalCreterias.Dental.HasValue)
        {
            hospitals = hospitals.Where(h => h.Dental == hospitalCreterias.Dental);
        }
        hospitals = hospitals.Where(h => h.IsBlackList == hospitalCreterias.IsBlackList);
        hospitals = sortBy switch
        {
            HospitalSortBy.NameAscending => hospitals.OrderBy(h => h.HospitalName),
            HospitalSortBy.NameDescending => hospitals.OrderByDescending(h => h.HospitalName),
            HospitalSortBy.CityAscending => hospitals.OrderBy(h => h.City != null ? h.City.CityName : string.Empty),
            HospitalSortBy.CityDescending => hospitals.OrderByDescending(h => h.City != null ? h.City.CityName : string.Empty),
            _ => hospitals.OrderBy(h => h.HospitalId),
        };
        var viewModelList = hospitals.Select(h => h.ToHospitalViewModel(hospitalCreterias.Language));
        return await PagedList<HospitalViewModel>.CreateAsync(viewModelList, pagingCreterias.PageNumber, pagingCreterias.PageSize);
    }
    public async Task UpdateAsync()
    {
        await _context.SaveChangesAsync();
    }
    public async Task DeleteAsync(int id)
    {
        var hospital = await _context.Hospitals.FindAsync(id);
        if (hospital != null)
        {
            _context.Hospitals.Remove(hospital);
            await _context.SaveChangesAsync();
        }
    }


    public async Task<int> BulkDeleteAsync(List<int> hospitalIds)
    {
        var totalRecordDeleted = await _context.Hospitals
           .Where(h => hospitalIds.Contains(h.HospitalId))
           .ExecuteDeleteAsync();
        return totalRecordDeleted;
    }

    public async Task DeleteAllAsync()
    {
        await _context.Hospitals.ExecuteDeleteAsync();
    }
}
