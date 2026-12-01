namespace FaweysBankingApp.Models.Shared;

public class PreviewViewModel
{
    public string Message { get; set; } = "";
    public List<KeyValuePair<string, string>> Lines { get; set; } = [];
}