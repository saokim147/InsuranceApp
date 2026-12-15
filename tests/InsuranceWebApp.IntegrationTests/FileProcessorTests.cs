using System.Text;

using ClosedXML.Excel;

using InsuranceWebApp.Data;
using InsuranceWebApp.Services;

namespace InsuranceWebApp.IntegrationTests;

public class FileProcessorTests
{
    private static MemoryStream CsvStream(string content) =>
        new(Encoding.UTF8.GetBytes(content));

    [Fact]
    public async Task Csv_ParsesRowsWithFlagsAndEnglishColumns()
    {
        var csv = "HospitalName,HospitalAddress,PhoneNumber,IsPublicHospital,InPatient,OutPatient,Dental,HospitalNameEn,Note\n"
            + "Bệnh viện A,1 Lê Lợi,0900000000,x,,true,no,Hospital A,Ghi chú\n"
            + "Bệnh viện B,2 Trần Hưng Đạo,,,,,,,,\n";
        var processor = new CsvFileProcessor();

        var hospitals = await processor.ProcessFileAsync(CsvStream(csv), isBlackList: false);

        Assert.Equal(2, hospitals.Count);
        var first = hospitals[0];
        Assert.Equal("Bệnh viện A", first.HospitalName);
        Assert.Equal("0900000000", first.PhoneNumber);
        Assert.True(first.IsPublicHospital);
        Assert.False(first.InPatient);
        Assert.True(first.OutPatient);
        Assert.False(first.Dental);
        Assert.Equal("Hospital A", first.HospitalNameEn);
        Assert.Equal("Ghi chú", first.Note);
        var second = hospitals[1];
        Assert.Equal("Bệnh viện B", second.HospitalName);
        Assert.Null(second.PhoneNumber);
        Assert.False(second.IsPublicHospital);
    }

    [Fact]
    public async Task Csv_ThrowsWithRowNumber_WhenRequiredColumnIsMissing()
    {
        var csv = "HospitalName,PhoneNumber\nBệnh viện C,0900000000\n";
        var processor = new CsvFileProcessor();

        var ex = await Assert.ThrowsAsync<InvalidDataException>(
            () => processor.ProcessFileAsync(CsvStream(csv), isBlackList: false));

        Assert.Contains("Row 2", ex.Message);
    }

    [Fact]
    public async Task Excel_ParsesRowsByHeader()
    {
        using var workbook = new XLWorkbook();
        var worksheet = workbook.Worksheets.Add("Hospitals");
        worksheet.Cell(1, 1).Value = "HospitalName";
        worksheet.Cell(1, 2).Value = "HospitalAddress";
        worksheet.Cell(1, 3).Value = "IsPublicHospital";
        worksheet.Cell(1, 4).Value = "Note";
        worksheet.Cell(2, 1).Value = "Bệnh viện D";
        worksheet.Cell(2, 2).Value = "3 Nguyễn Trãi";
        worksheet.Cell(2, 3).Value = "x";
        worksheet.Cell(2, 4).Value = "Ghi chú";
        worksheet.Cell(3, 1).Value = "Bệnh viện E";
        worksheet.Cell(3, 2).Value = "4 Lý Thường Kiệt";
        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        var processor = new ExcelFileProcessor();

        var hospitals = await processor.ProcessFileAsync(stream, isBlackList: true);

        Assert.Equal(2, hospitals.Count);
        Assert.Equal("Bệnh viện D", hospitals[0].HospitalName);
        Assert.True(hospitals[0].IsPublicHospital);
        Assert.Equal("Ghi chú", hospitals[0].Note);
        Assert.All(hospitals, h => Assert.True(h.IsBlackList));
    }

    [Fact]
    public void Factory_SelectsProcessorByExtension_AndRejectsUnsupported()
    {
        var factory = new FileProcessorFactory([new CsvFileProcessor(), new ExcelFileProcessor()]);

        Assert.IsType<CsvFileProcessor>(factory.GetProcessor(".csv"));
        Assert.IsType<ExcelFileProcessor>(factory.GetProcessor(".XLSX"));
        Assert.Throws<NotSupportedException>(() => factory.GetProcessor(".txt"));
    }
}
