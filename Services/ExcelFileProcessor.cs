using System.Reflection;
using ClosedXML.Excel;
using InsuranceWebApp.Data;

namespace InsuranceWebApp.Services
{
    public class ExcelFileProcessor : IFileProcessor
    {
        public string[] SupportedExtensions => [".xls", ".xlsx"];

        public bool CanProcess(string fileExtension)
        {
            return SupportedExtensions.Contains(fileExtension, StringComparer.OrdinalIgnoreCase);
        }

        public Task<List<Hospital>> ProcessFileAsync(Stream fileStream, bool isBlackList)
        {
            using var workbook = new XLWorkbook(fileStream);
            var worksheet = workbook.Worksheets.First();
            var usedRows = worksheet.RowsUsed().ToList();
            if (usedRows.Count == 0)
            {
                throw new InvalidDataException("The file contains no rows.");
            }
            var columns = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
            foreach (var cell in usedRows[0].CellsUsed())
            {
                columns[cell.GetString().Trim()] = cell.Address.ColumnNumber;
            }
            var mappings = new List<(PropertyInfo Property, int ColumnNumber)>();
            foreach (var property in typeof(HospitalImportRow).GetProperties())
            {
                if (columns.TryGetValue(property.Name, out var columnNumber))
                {
                    mappings.Add((property, columnNumber));
                }
            }

            var hospitals = new List<Hospital>();
            foreach (var row in usedRows.Skip(1))
            {
                var importRow = new HospitalImportRow();
                foreach (var (property, columnNumber) in mappings)
                {
                    property.SetValue(importRow, row.Cell(columnNumber).GetString());
                }
                hospitals.Add(importRow.ToHospital(isBlackList, row.RowNumber()));
            }
            return Task.FromResult(hospitals);
        }
    }
}
