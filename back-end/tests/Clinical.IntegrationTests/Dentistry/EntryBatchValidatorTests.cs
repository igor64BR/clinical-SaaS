using Clinical.Dentistry;
using Clinical.Dentistry.Odontogram;

namespace Clinical.IntegrationTests.Dentistry;

public sealed class EntryBatchValidatorTests
{
    private static readonly Guid Evolution = Guid.NewGuid();
    private static readonly Guid Procedure = Guid.NewGuid();
    private static readonly HashSet<Guid> Active = [Procedure];

    private static EntryBatchRequest Batch(params EntryItemRequest[] items) => new(Evolution, items);

    private static EntryItemRequest Caries(int? tooth = 36, params string[] faces) => new(tooth, faces, "condition", "caries", null, null);

    [Theory]
    [InlineData(11)]
    [InlineData(18)]
    [InlineData(28)]
    [InlineData(38)]
    [InlineData(48)]
    [InlineData(51)]
    [InlineData(55)]
    [InlineData(65)]
    [InlineData(75)]
    [InlineData(85)]
    public void Valid_fdi_numbers_pass(int tooth) => Assert.True(Fdi.IsValid(tooth));

    [Theory]
    [InlineData(0)]
    [InlineData(10)]
    [InlineData(19)]
    [InlineData(49)]
    [InlineData(56)]
    [InlineData(86)]
    [InlineData(91)]
    [InlineData(-11)]
    public void Invalid_fdi_numbers_fail(int tooth) => Assert.False(Fdi.IsValid(tooth));

    [Fact]
    public void Dentitions_have_32_and_20_teeth_and_never_overlap()
    {
        Assert.Equal(32, Fdi.Permanent.Count);
        Assert.Equal(20, Fdi.Deciduous.Count);
        Assert.Empty(Fdi.Permanent.Intersect(Fdi.Deciduous));
    }

    [Fact]
    public void Carious_occlusal_surface_is_valid()
    {
        Assert.Empty(EntryBatchValidator.Validate(Batch(Caries(36, "O")), Active));
    }

    [Fact]
    public void Unknown_tooth_is_reported_on_the_tooth_field_of_its_item()
    {
        var errors = EntryBatchValidator.Validate(Batch(Caries(36, "O"), Caries(19)), Active);

        Assert.Equal(["items[1].tooth"], errors.Keys);
    }

    [Fact]
    public void Unknown_face_is_reported()
    {
        Assert.Contains("items[0].faces", EntryBatchValidator.Validate(Batch(Caries(36, "X")), Active).Keys);
    }

    [Theory]
    [InlineData("missing")]
    [InlineData("implant")]
    [InlineData("extraction-indicated")]
    public void Whole_tooth_conditions_reject_faces(string code)
    {
        var item = new EntryItemRequest(36, ["M"], "condition", code, null, null);

        Assert.Contains("items[0].faces", EntryBatchValidator.Validate(Batch(item), Active).Keys);
        Assert.Empty(EntryBatchValidator.Validate(Batch(item with { Faces = [] }), Active));
    }

    [Fact]
    public void Unknown_condition_code_is_reported()
    {
        var item = new EntryItemRequest(36, [], "condition", "unicorn", null, null);

        Assert.Contains("items[0].code", EntryBatchValidator.Validate(Batch(item), Active).Keys);
    }

    [Fact]
    public void Done_procedure_needs_an_active_catalog_procedure()
    {
        var ok = new EntryItemRequest(36, ["O"], "procedure", null, Procedure, "done");
        var inactive = ok with { ProcedureId = Guid.NewGuid() };

        Assert.Empty(EntryBatchValidator.Validate(Batch(ok), Active));
        Assert.Contains("items[0].procedureId", EntryBatchValidator.Validate(Batch(inactive), Active).Keys);
    }

    [Fact]
    public void Planned_status_is_rejected_because_it_comes_from_the_plan()
    {
        var item = new EntryItemRequest(36, [], "procedure", null, Procedure, "planned");

        Assert.Contains("items[0].status", EntryBatchValidator.Validate(Batch(item), Active).Keys);
    }

    [Fact]
    public void Evolution_and_items_are_required_and_bounded()
    {
        Assert.Contains("evolutionId", EntryBatchValidator.Validate(new EntryBatchRequest(null, [Caries()]), Active).Keys);
        Assert.Contains("items", EntryBatchValidator.Validate(Batch(), Active).Keys);
        Assert.Contains("items", EntryBatchValidator.Validate(Batch([.. Enumerable.Repeat(Caries(), EntryBatchValidator.MaxItems + 1)]), Active).Keys);
    }

    [Fact]
    public void Normalize_keeps_canonical_order_and_drops_duplicates_and_case()
    {
        Assert.Equal(["M", "O", "L"], EntryBatchValidator.Normalize(["l", "O", "m", "o"]));
        Assert.Empty(EntryBatchValidator.Normalize(null));
    }

    [Fact]
    public void Plan_item_must_be_pending_in_the_active_plan_and_match_procedure_and_tooth()
    {
        var planItem = Guid.NewGuid();
        var pending = new Dictionary<Guid, EntryBatchValidator.PendingPlanItem> { [planItem] = new(Procedure, 36) };
        var item = new EntryItemRequest(36, ["O"], "procedure", null, Procedure, "done", planItem);

        Assert.Empty(EntryBatchValidator.Validate(Batch(item), Active, pending));
        Assert.Contains("items[0].planItemId", EntryBatchValidator.Validate(Batch(item), Active).Keys);
        Assert.Contains("items[0].planItemId", EntryBatchValidator.Validate(Batch(item with { Tooth = 37 }), Active, pending).Keys);
        Assert.Contains("items[0].planItemId", EntryBatchValidator.Validate(Batch(item with { ProcedureId = Guid.NewGuid() }), Active, pending).Keys);
        Assert.Contains("items[1].planItemId", EntryBatchValidator.Validate(Batch(item, item), Active, pending).Keys);
    }
}
