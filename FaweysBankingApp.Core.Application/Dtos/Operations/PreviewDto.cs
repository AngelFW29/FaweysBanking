namespace FaweysBankingApp.Core.Application.Dtos.Operations;

public class PreviewDto
{
    public string Message { get; set; } = "";
    public List<KeyValuePair<string, string>> Lines { get; set; } = [];
}