namespace Clinical.Dentistry.Procedures;

/// <summary>Starter catalog of a dentistry unit (RF-ODO-11). Names are pt-BR data, prices are placeholders the unit admin edits.</summary>
public static class DefaultProcedureCatalog
{
    public sealed record Item(string Code, string Name, decimal DefaultPrice);

    public static IReadOnlyList<Item> Items { get; } =
    [
        new("EVAL-1", "Avaliação inicial", 120m),
        new("PROPHY", "Profilaxia", 150m),
        new("SCALING", "Raspagem supragengival", 180m),
        new("SEALANT", "Selante", 90m),
        new("REST-1F", "Restauração de resina, 1 face", 180m),
        new("REST-2F", "Restauração de resina, 2 faces", 240m),
        new("REST-3F", "Restauração de resina, 3 ou mais faces", 320m),
        new("EXTRACT-SIMPLE", "Extração simples", 200m),
        new("ENDO-ANT", "Tratamento de canal, dente anterior", 650m),
        new("ENDO-PREMOLAR", "Tratamento de canal, pré-molar", 800m),
        new("ENDO-MOLAR", "Tratamento de canal, molar", 1100m),
        new("CROWN-CERAMIC", "Coroa de cerâmica", 1500m),
        new("XRAY-PERIAPICAL", "Radiografia periapical", 40m),
    ];
}
