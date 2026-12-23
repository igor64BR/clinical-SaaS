using Clinical.Catalog.Services;

namespace Clinical.IntegrationTests.Catalog;

public sealed class ServiceRequestValidatorTests
{
    [Fact]
    public void Valid_request_has_no_errors() =>
        Assert.Empty(ServiceRequestValidator.Validate(new ServiceRequest("Cleaning", 30, 150.50m)));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Blank_name_is_rejected(string? name) =>
        Assert.Contains("name", ServiceRequestValidator.Validate(new ServiceRequest(name, 30, 10m)).Keys);

    [Fact]
    public void Name_over_120_chars_is_rejected() =>
        Assert.Contains("name", ServiceRequestValidator.Validate(new ServiceRequest(new string('a', 121), 30, 10m)).Keys);

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(4)]
    [InlineData(481)]
    [InlineData(-30)]
    public void Duration_out_of_range_is_rejected(int? minutes) =>
        Assert.Contains("durationMinutes", ServiceRequestValidator.Validate(new ServiceRequest("A", minutes, 10m)).Keys);

    [Theory]
    [InlineData(5)]
    [InlineData(480)]
    public void Duration_bounds_are_accepted(int minutes) =>
        Assert.Empty(ServiceRequestValidator.Validate(new ServiceRequest("A", minutes, 0m)));

    [Theory]
    [InlineData(-0.01)]
    [InlineData(10.123)]
    [InlineData(10000000)]
    public void Invalid_price_is_rejected(double price) =>
        Assert.Contains("price", ServiceRequestValidator.Validate(new ServiceRequest("A", 30, (decimal)price)).Keys);

    [Fact]
    public void Missing_price_is_rejected() =>
        Assert.Contains("price", ServiceRequestValidator.Validate(new ServiceRequest("A", 30, null)).Keys);

    [Fact]
    public void Clinician_request_needs_unit_and_list()
    {
        var errors = ServiceRequestValidator.Validate(new ClinicianSetRequest(null, null));

        Assert.Contains("unitId", errors.Keys);
        Assert.Contains("clinicianIds", errors.Keys);
    }

    [Fact]
    public void Clinician_list_over_the_cap_is_rejected()
    {
        var ids = Enumerable.Range(0, ServiceRequestValidator.MaxCliniciansPerCall + 1).Select(_ => Guid.NewGuid()).ToList();

        Assert.Contains("clinicianIds", ServiceRequestValidator.Validate(new ClinicianSetRequest(Guid.NewGuid(), ids)).Keys);
    }

    [Fact]
    public void Name_key_ignores_case_and_outer_spaces() =>
        Assert.Equal("limpeza", ServiceRequestValidator.KeyOf("  Limpeza "));
}
