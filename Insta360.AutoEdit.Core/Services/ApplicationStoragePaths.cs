namespace Insta360.AutoEdit.Core.Services;
/// <summary>Portable application-owned data stays beside the executable.
/// User source videos and explicit export destinations are separate.</summary>
public static class ApplicationStoragePaths
{
    public static string Root {get;}=Path.Combine(AppContext.BaseDirectory,"data");
    public static string Analysis {get;}=Path.Combine(Root,"analysis");
    public static string Work {get;}=Path.Combine(Root,"work");
    public static string Logs {get;}=Path.Combine(Root,"logs");
    public static string Cache {get;}=Path.Combine(Root,"cache");
}
