using System.Text.Json.Serialization;

namespace HelloDurable
{
    public class SyncOperationRequestDto
    {
        [JsonPropertyName("CorrelationId")]
        public string CorrelationId { get; set; }

        [JsonPropertyName("Body")]
        public SyncOperationRequest Body { get; set; }

        [JsonPropertyName("StartActivity")]
        public string? StartActivity { get; set; }
    }
}