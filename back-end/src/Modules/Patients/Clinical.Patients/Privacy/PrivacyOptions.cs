namespace Clinical.Patients.Privacy;

/// <summary>Versions of the documents the data subject must accept. A new version asks everyone to accept again.</summary>
public sealed class PrivacyOptions
{
    public const string Section = "Privacy";

    public string TermsVersion { get; set; } = "1";

    public string PolicyVersion { get; set; } = "1";
}
