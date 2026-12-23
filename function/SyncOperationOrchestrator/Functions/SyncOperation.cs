using Azure.Messaging.ServiceBus;
using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask.Client;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace HelloDurable
{
    public class SyncOperation
    {
        private readonly ILogger<SyncOperation> _logger;

        public SyncOperation(IConfiguration configuration, ILogger<SyncOperation> logger)
        {
            if (logger == null) throw new ArgumentNullException(nameof(logger), "Logger cannot be null.");
            _logger = logger;
        }

        /// <summary>
        /// Function app that triggers upon receiving a message for given ServiceBus queue.
        /// Peek-Lock is present due to AutoCompleteMessages being set to false.  
        /// Logs all operations for observability.    
        /// </summary>
        [Function("SyncOperation")]
        public async Task Run(
            [ServiceBusTrigger("%SyncPersonServiceBusQueueName%", Connection = "ServiceBusConnection")] ServiceBusReceivedMessage message,
            ServiceBusMessageActions messageActions,
            [DurableClient] DurableTaskClient client,
            FunctionContext context)
        {
            if (Convert.ToBoolean(message.ApplicationProperties["force-deadletter"]) == true)
            {
                await messageActions.DeadLetterMessageAsync(message);
                _logger.LogInformation("SyncOperation force deadlettered for MessageId={MessageId}, CorrelationId={CorrelationId}", message?.MessageId, message?.CorrelationId);

                return;
            }

            try
            {
                await ProcessMessageAsync(message, client);

                // Explicitly complete the message for this function only (host.json has autoComplete=false)
                await messageActions.CompleteMessageAsync(message);
                _logger.LogInformation("SyncOperation COMPLETE for MessageId={MessageId}, CorrelationId={CorrelationId}", message?.MessageId, message?.CorrelationId);
            }
            catch (Exception ex)
            {
                await messageActions.DeadLetterMessageAsync(
                        message,
                        new System.Collections.Generic.Dictionary<string, object>(),
                        "TransientFailure",
                        "Failed to start orchestration");

                _logger.LogError(ex, "SyncOperation - Exception occurred for MessageId={MessageId}, CorrelationId={CorrelationId}", message?.MessageId, message?.CorrelationId);
            }
        }

        private async Task ProcessMessageAsync(ServiceBusReceivedMessage message, DurableTaskClient durableClient)
        {
            string? correlationId = message?.CorrelationId;

            var body = StringHelper.DeserializeFromJson<SyncOperationRequest>(message?.Body.ToString());
            // Build minimal orchestration input — pass identifiers and small payload only.
            var orchestrationInput = new SyncOperationRequestDto
            {
                Body = body,
                CorrelationId = correlationId,
                StartActivity = message.ApplicationProperties["Start"]?.ToString(),
            };

            var orchestratorName = "SyncOperationOrchestrator";

            _logger.LogInformation("SyncOperation - starting orchestration Orchestrator={Orchestrator} MessageId={MessageId} SyncId={SyncId} CorrelationId={CorrelationId}",
                orchestratorName, message?.MessageId, orchestrationInput.Body.SyncId, orchestrationInput.CorrelationId);

            // Start the orchestration and capture the instance id(unused for now but useful for tracking/logging)
            var instanceId = await durableClient.ScheduleNewOrchestrationInstanceAsync(orchestratorName, orchestrationInput);
        }
    }
}