using Clinical.Dentistry;
using Clinical.Dentistry.Treatment;

namespace Clinical.IntegrationTests.Dentistry;

public sealed class PlanItemsValidatorTests
{
    private static readonly Guid Procedure = Guid.NewGuid();
    private static readonly HashSet<Guid> Active = [Procedure];

    private static PlanItemsRequest One(PlanItemRequest item) => new([item]);

    private static PlanItemRequest Valid() => new(Procedure, 36, ["O"], 1, 100m, 1);

    [Fact]
    public void Valid_item_and_empty_list_pass()
    {
        Assert.Empty(PlanItemsValidator.Validate(One(Valid()), Active));
        Assert.Empty(PlanItemsValidator.Validate(new PlanItemsRequest([]), Active));
        Assert.Empty(PlanItemsValidator.Validate(One(Valid() with { Tooth = null, Faces = null, UnitPrice = null }), Active));
    }

    [Fact]
    public void Missing_list_is_an_error()
    {
        Assert.Contains("items", PlanItemsValidator.Validate(new PlanItemsRequest(null), Active).Keys);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(100)]
    public void Quantity_is_between_1_and_99(int quantity)
    {
        Assert.Contains("items[0].quantity", PlanItemsValidator.Validate(One(Valid() with { Quantity = quantity }), Active).Keys);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(21)]
    public void Stage_is_between_1_and_20(int stage)
    {
        Assert.Contains("items[0].stage", PlanItemsValidator.Validate(One(Valid() with { Stage = stage }), Active).Keys);
    }

    [Fact]
    public void Faces_without_tooth_and_bad_tooth_and_negative_price_are_errors()
    {
        Assert.Contains("items[0].faces", PlanItemsValidator.Validate(One(Valid() with { Tooth = null }), Active).Keys);
        Assert.Contains("items[0].tooth", PlanItemsValidator.Validate(One(Valid() with { Tooth = 19 }), Active).Keys);
        Assert.Contains("items[0].unitPrice", PlanItemsValidator.Validate(One(Valid() with { UnitPrice = -1m }), Active).Keys);
    }

    [Fact]
    public void Unknown_or_missing_procedure_is_an_error()
    {
        Assert.Contains("items[0].procedureId", PlanItemsValidator.Validate(One(Valid() with { ProcedureId = Guid.NewGuid() }), Active).Keys);
        Assert.Contains("items[0].procedureId", PlanItemsValidator.Validate(One(Valid() with { ProcedureId = null }), Active).Keys);
    }

    [Fact]
    public void Too_many_items_are_rejected()
    {
        var items = new PlanItemsRequest([.. Enumerable.Repeat(Valid(), PlanItemsValidator.MaxItems + 1)]);

        Assert.Contains("items", PlanItemsValidator.Validate(items, Active).Keys);
    }
}
