using InsuranceWebApp.Data;

namespace InsuranceWebApp.Services
{
    /// <summary>
    /// One row of an imported CSV/Excel file. Column headers must match the property
    /// names (the same headers produced by the CSV/Excel export).
    /// </summary>
    public class HospitalImportRow
    {
        public string? HospitalName { get; set; }
        public string? HospitalAddress { get; set; }
        public string? PhoneNumber { get; set; }
        public string? BillingTime { get; set; }
        public string? InsuranceAndDirectBilling { get; set; }
        public string? Note { get; set; }
        public string? HospitalNameEn { get; set; }
        public string? HospitalAddressEn { get; set; }
        public string? BillingTimeEn { get; set; }
        public string? InsuranceAndDirectBillingEn { get; set; }
        public string? NoteEn { get; set; }
        public string? IsPublicHospital { get; set; }
        public string? InPatient { get; set; }
        public string? OutPatient { get; set; }
        public string? Dental { get; set; }

        public Hospital ToHospital(bool isBlackList, int rowNumber)
        {
            if (string.IsNullOrWhiteSpace(HospitalName) || string.IsNullOrWhiteSpace(HospitalAddress))
            {
                throw new InvalidDataException($"Row {rowNumber}: 'HospitalName' and 'HospitalAddress' are required.");
            }
            return new Hospital
            {
                HospitalName = NullIfWhiteSpace(HospitalName)!,
                HospitalAddress = NullIfWhiteSpace(HospitalAddress)!,
                PhoneNumber = NullIfWhiteSpace(PhoneNumber),
                BillingTime = NullIfWhiteSpace(BillingTime),
                InsuranceAndDirectBilling = NullIfWhiteSpace(InsuranceAndDirectBilling),
                Note = NullIfWhiteSpace(Note),
                HospitalNameEn = NullIfWhiteSpace(HospitalNameEn),
                HospitalAddressEn = NullIfWhiteSpace(HospitalAddressEn),
                BillingTimeEn = NullIfWhiteSpace(BillingTimeEn),
                InsuranceAndDirectBillingEn = NullIfWhiteSpace(InsuranceAndDirectBillingEn),
                NoteEn = NullIfWhiteSpace(NoteEn),
                IsPublicHospital = ToFlag(IsPublicHospital),
                InPatient = ToFlag(InPatient),
                OutPatient = ToFlag(OutPatient),
                Dental = ToFlag(Dental),
                IsBlackList = isBlackList,
                Latitude = 0,
                Longitude = 0
            };
        }

        internal static string? NullIfWhiteSpace(string? value) =>
            string.IsNullOrWhiteSpace(value) ? null : value.Trim();

        /// <summary>Interprets "x", "true", "yes" or "1" (case-insensitive) as checked; anything else as unchecked.</summary>
        internal static bool ToFlag(string? value) =>
            value?.Trim().ToLowerInvariant() is "x" or "true" or "yes" or "1";
    }
}
