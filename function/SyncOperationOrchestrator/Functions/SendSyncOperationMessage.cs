using System.Text.Json;
using System.Text.Json.Serialization;
using Azure.Messaging.ServiceBus;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace HelloDurable
{
    /// <summary>
    /// Debug helper: enqueues a message on the SyncOperation queue so the ServiceBusTrigger can be exercised from Postman.
    /// </summary>
    public class SendSyncOperationMessage
    {
        private readonly ServiceBusClient _client;
        private readonly string _queueName;
        private readonly ILogger<SendSyncOperationMessage> _logger;

        public SendSyncOperationMessage(ServiceBusClient client, IConfiguration configuration, ILogger<SendSyncOperationMessage> logger)
        {
            _client = client ?? throw new ArgumentNullException(nameof(client));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _queueName = configuration["SyncPersonServiceBusQueueName"]
                ?? throw new InvalidOperationException("SyncPersonServiceBusQueueName is not configured.");
        }

        /// <summary>
        /// POST /api/sync-operation/send
        /// { "syncId": "abc", "start": "SyncOperationC", "forceDeadLetter": false, "correlationId": "optional" }
        /// Only syncId is required. Function-level auth, so a key is needed when deployed but not locally.
        /// </summary>
        [Function("SendSyncOperationMessage")]
        public async Task<IActionResult> Run(
            [HttpTrigger(AuthorizationLevel.Function, "post", Route = "sync-operation/send")] HttpRequest req)
        {
            SendRequest? input;
            try
            {
                input = await req.ReadFromJsonAsync<SendRequest>(req.HttpContext.RequestAborted);
            }
            catch (JsonException ex)
            {
                return new BadRequestObjectResult($"Invalid JSON body: {ex.Message}");
            }

            if (string.IsNullOrWhiteSpace(input?.SyncId))
                return new BadRequestObjectResult("syncId is required.");

            var message = new ServiceBusMessage(StringHelper.SerializeToJson(new SyncOperationRequest { SyncId = input.SyncId }))
            {
                MessageId = Guid.NewGuid().ToString(),
                CorrelationId = string.IsNullOrWhiteSpace(input.CorrelationId) ? Guid.NewGuid().ToString() : input.CorrelationId,
                ContentType = "application/json",
            };

            // SyncOperation reads both of these unconditionally, so they must always be present.
            message.ApplicationProperties["force-deadletter"] = input.ForceDeadLetter;
            message.ApplicationProperties["Start"] = input.Start ?? string.Empty;

            await using var sender = _client.CreateSender(_queueName);
            await sender.SendMessageAsync(message, req.HttpContext.RequestAborted);
            _logger.LogInformation("SendSyncOperationMessage - enqueued MessageId={MessageId} SyncId={SyncId} CorrelationId={CorrelationId} Start={Start} ForceDeadLetter={ForceDeadLetter}",
                message.MessageId, input.SyncId, message.CorrelationId, input.Start, input.ForceDeadLetter);

            return new AcceptedResult(string.Empty, new
            {
                message.MessageId,
                message.CorrelationId,
                Queue = _queueName,
                input.SyncId,
                Start = input.Start ?? string.Empty,
                input.ForceDeadLetter,
            });
        }

        private class SendRequest
        {
            [JsonPropertyName("syncId")]
            public string? SyncId { get; set; }

            [JsonPropertyName("start")]
            public string? Start { get; set; }

            [JsonPropertyName("forceDeadLetter")]
            public bool ForceDeadLetter { get; set; }

            [JsonPropertyName("correlationId")]
            public string? CorrelationId { get; set; }
        }
    }
}