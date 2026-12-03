namespace HandwrittenEvaluator.Core.Models;

public sealed class ImageData
{
    public string Name { get; set; } = "";
    public string MediaType { get; set; } = "image/jpeg";
    public string Base64 { get; set; } = "";
    public string DataUrl => $"data:{MediaType};base64,{Base64}";
}

public sealed class ClaudeSettings
{
    public string ApiKey { get; set; } = "";
    public string Model { get; set; } = "claude-sonnet-5-5";
    public string Endpoint { get; set; } = "https://api.anthropic.com/v1/messages";
    public bool Remember { get; set; }
}

public static class SampleData
{
    public static QuestionSpec Photosynthesis() => new()
    {
        Question = "Explain the process of photosynthesis.",
        MaxMarks = 10,
        Strictness = Strictness.Balanced,
        ModelAnswer = "Photosynthesis is the process by which green plants convert light energy into chemical energy. " +
                      "Using chlorophyll in the chloroplasts, plants absorb sunlight and use it to combine carbon dioxide from " +
                      "the air with water from the soil, producing glucose and releasing oxygen as a by-product. " +
                      "The overall equation is 6CO2 + 6H2O + light -> C6H12O6 + 6O2.",
        KeyPointsText = string.Join('\n',
            "Light energy is converted into chemical energy",
            "Carbon dioxide and water are the raw materials",
            "Glucose and oxygen are produced",
            "Takes place in chloroplasts using chlorophyll",
            "Correct overall equation is given")
    };
}
