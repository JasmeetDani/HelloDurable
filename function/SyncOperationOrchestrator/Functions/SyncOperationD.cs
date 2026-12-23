using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace HelloDurable
{
    public class SyncOperationDActivity
    {
        private readonly ILogger<SyncOperationDActivity> _logger;

        public SyncOperationDActivity(ILogger<SyncOperationDActivity> logger)
        {
            if (logger == null)
                throw new ArgumentNullException(nameof(logger), "Logger cannot be null.");

            _logger = logger;
        }

        [Function(nameof(SyncOperationD))]
        public async Task<string> SyncOperationD([ActivityTrigger] string input, FunctionContext context)
        {
            var data = StringHelper.DeserializeFromJson<SyncOperationRequestDto>(input);
            _logger.LogInformation($"SyncOperationD called with SyncId={data.Body.SyncId} CorrelationId={data.CorrelationId}");

            try
            {
                // Do work here

                _logger.LogInformation($"SyncOperationD Success");
            }
            catch (Exception ex)
            {
                return "Fail";
            }

            return nameof(SyncOperationD);
        }
    }
}