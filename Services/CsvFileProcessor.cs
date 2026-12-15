using System.Globalization;
using CsvHelper;
using CsvHelper.Configuration;
using InsuranceWebApp.Data;

namespace InsuranceWebApp.Services
{
    public class CsvFileProcessor : IFileProcessor
    {
        public string[] SupportedExtensions => [".csv"];

        public bool CanProcess(string fileExtension)
        {
            return SupportedExtensions.Contains(fileExtension, StringComparer.OrdinalIgnoreCase);
        }

        public async Task<List<Hospital>> ProcessFileAsync(Stream fileStream, bool isBlackList)
        {
            using var reader = new StreamReader(fileStream);
            using var csv = new CsvReader(reader, new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                PrepareHeaderForMatch = args => args.Header.Trim(),
                MissingFieldFound = null,
                HeaderValidated = null,
            });
            var hospitals = new List<Hospital>();
            // Row 1 is the header, data rows start at 2.
            var rowNumber = 1;
            await foreach (var row in csv.GetRecordsAsync<HospitalImportRow>())
            {
                rowNumber++;
                hospitals.Add(row.ToHospital(isBlackList, rowNumber));
            }
            return hospitals;
        }
    }
}
