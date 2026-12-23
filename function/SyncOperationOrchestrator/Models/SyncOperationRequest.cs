using System.Text.Json.Serialization;

namespace HelloDurable
{
    public class SyncOperationRequest
    {
        [JsonPropertyName("SyncId")]
        public string SyncId { get; set; }
    }
}