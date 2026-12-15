using InsuranceWebApp.Data;
using InsuranceWebApp.Helper;
using InsuranceWebApp.Models;

using Microsoft.EntityFrameworkCore;

namespace InsuranceWebApp.Repository;

public class LocationRepository : ILocationRepository
{
    private const string SearchCollation = "SQL_LATIN1_GENERAL_CP1_CI_AI";

    private readonly HospitalDbContext _context;

    public LocationRepository(HospitalDbContext context)
    {
        _context = context;
    }

    public async Task<CityDTO?> GetCityByIdAsync(int? cityId, string lang)
    {
        if (!cityId.HasValue)
        {
            return null;
        }

        var city = await _context.Cities
            .Where(c => c.CityId == cityId.Value)
            .Select(c => c.ToCityDTO(lang))
            .FirstOrDefaultAsync();
        return city;
    }

    public async Task<DistrictDTO?> GetDistrictByIdAsync(int? districtId, string lang)
    {
        if (!districtId.HasValue)
        {
            return null;
        }
        var district = await _context.Districts
            .Where(d => d.DistrictId == districtId.Value)
            .Select(d => d.ToDistrictDTO(lang))
            .FirstOrDefaultAsync();
        return district;
    }

    public async Task<WardDTO?> GetWardByIdAsync(int? wardId, string lang)
    {
        if (!wardId.HasValue)
        {
            return null;
        }
        var ward = await _context.Wards
            .Where(w => w.WardId == wardId.Value)
            .Select(w => w.ToWardDTO(lang))
            .FirstOrDefaultAsync();
        return ward;
    }

    public async Task<List<CityDTO>> FindCitiesAsync(string cityName, string lang)
    {
        var cities = _context.Cities.AsQueryable();
        if (!string.IsNullOrEmpty(cityName))
        {
            cityName = cityName.RemoveDiacritics().ToLower();
            cities = cities.Where(city => city != null &&
                EF.Functions.Like(
                    EF.Functions.Collate(city.CityName.ToLower(), SearchCollation),
                    $"%{cityName}%"));
        }
        return await cities.Select(c => c.ToCityDTO(lang))
            .ToListAsync();
    }

    public async Task<List<DistrictDTO>> FindDistrictsAsync(string districtName, string cityName, string lang)
    {
        var districts = _context.Districts.AsQueryable();
        if (!string.IsNullOrEmpty(cityName))
        {
            cityName = cityName.RemoveDiacritics().ToLower();
            districts = districts.Where(district => district.City != null &&
                EF.Functions.Like(
                    EF.Functions.Collate(district.City.CityName.ToLower(), SearchCollation),
                    $"%{cityName}%"));
        }
        if (!string.IsNullOrEmpty(districtName))
        {
            districtName = districtName.RemoveDiacritics().ToLower();
            districts = districts.Where(district =>
                EF.Functions.Like(
                    EF.Functions.Collate(district.DistrictName.ToLower(), SearchCollation),
                    $"%{districtName}%"));
        }
        return await districts.Select(d => d.ToDistrictDTO(lang))
            .ToListAsync();
    }

    public async Task<List<WardDTO>> FindWardsAsync(string wardName, string districtName, string lang)
    {
        var wards = _context.Wards.AsQueryable();
        if (!string.IsNullOrEmpty(districtName))
        {
            districtName = districtName.RemoveDiacritics().ToLower();
            wards = wards.Where(ward => ward.District != null &&
                EF.Functions.Like(
                    EF.Functions.Collate(ward.District.DistrictName.ToLower(), SearchCollation),
                    $"%{districtName}%"));
        }

        if (!string.IsNullOrEmpty(wardName))
        {
            wardName = wardName.RemoveDiacritics().ToLower();
            wards = wards.Where(ward =>
                EF.Functions.Like(
                    EF.Functions.Collate(ward.WardName.ToLower(), SearchCollation),
                    $"%{wardName}%"));
        }
        return await wards.Select(w => w.ToWardDTO(lang))
            .ToListAsync();
    }
}
