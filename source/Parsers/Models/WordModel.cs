namespace CopyWords.Parsers.Models
{
    public record WordModel(
       string Word,
       SourceLanguage SourceLanguage,
       string? SoundUrl,
       string? SoundFileName,
       Definition Definition,
       IEnumerable<Variant> Variants,
       IEnumerable<Variant> Expressions);

    public record Definition(
        Headword Headword,
        string PartOfSpeech,
        string Endings, // only for Danish dictionary
        IEnumerable<Context> Contexts);

    public record Headword(
        string Original,
        string? English,
        string? Translation);

    public record Context(
        string ContextEN,
        string Position,
        IEnumerable<Meaning> Meanings);

    public record Meaning(
        string Original,
        string? Translation,
        string AlphabeticalPosition,
        string? Tag,
        string? ImageUrl,
        string? LookupUrl,
        IEnumerable<Example> Examples,
        string? ImageSearchPhrase = null);

    public record Example(
        string Original,
        string? Translation);

    /// <summary>
    /// List of related words (only for Danish dictionary)
    /// </summary>
    public record Variant(
        string Word,
        string Url);
}
