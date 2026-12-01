namespace BlazorWindowsAuthDemo;

public sealed class AdGroupOptions
{
    public const string SectionName = "AdGroups";

    public List<AdGroupMapping> Groups { get; set; } = [];
}

public sealed class AdGroupMapping
{
    public string Name { get; set; } = "";

    public string Role { get; set; } = "";
}
