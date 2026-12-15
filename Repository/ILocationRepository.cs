using InsuranceWebApp.Data;
namespace InsuranceWebApp.Repository;

/// <summary>
/// Read-only lookups over the geographic hierarchy (City -> District -> Ward).
/// </summary>
public interface ILocationRepository
{
    Task<CityDTO?> GetCityByIdAsync(int? cityId, string lang);
    Task<DistrictDTO?> GetDistrictByIdAsync(int? districtId, string lang);
    Task<WardDTO?> GetWardByIdAsync(int? wardId, string lang);
    Task<List<CityDTO>> FindCitiesAsync(string cityName, string lang);
    Task<List<DistrictDTO>> FindDistrictsAsync(string districtName, string cityName, string lang);
    Task<List<WardDTO>> FindWardsAsync(string wardName, string districtName, string lang);
}
