using InsuranceWebApp.Data;
using InsuranceWebApp.Helper;
using InsuranceWebApp.Models;
namespace InsuranceWebApp.Repository;

public interface IHospitalRepository
{
    Task InsertAsync(Hospital hospital);
    Task BulkInsertAsync(List<Hospital> hospitals);
    Task<Hospital> GetHospitalByIdAsync(int id);
    Task<List<HospitalDTO>> GetHospitalListAsync(string lang);
    Task<List<string>> FindHospitalNameAsync(HospitalFindCriterias hospitalCreterias);
    Task<PagedList<Hospital>> GetPagedListAsync(PagingCriteria pagingCreterias, HospitalSortBy sortBy = HospitalSortBy.NameAscending);
    Task<PagedList<HospitalViewModel>> FindAsync(PagingCriteria pagingCreterias, HospitalFindCriterias hospitalCreterias, HospitalSortBy sortBy = HospitalSortBy.NameAscending);
    Task UpdateAsync();
    Task DeleteAsync(int id);
    Task<List<FileResponseDTO>> GetFileResponseDTOAsync(bool isBlackList, string lang, string cityName);
    Task<int> BulkDeleteAsync(List<int> hospitalIds);
    Task DeleteAllAsync();
}
