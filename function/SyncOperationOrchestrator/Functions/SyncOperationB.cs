using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace HelloDurable
{
    public class SyncOperationBActivity
    {
        private readonly ILogger<SyncOperationBActivity> _logger;

        public SyncOperationBActivity(ILogger<SyncOperationBActivity> logger)
        {
            if (logger == null)
                throw new ArgumentNullException(nameof(logger), "Logger cannot be null.");

            _logger = logger;
        }

        [Function(nameof(SyncOperationB))]
        public async Task<string> SyncOperationB([ActivityTrigger] string input, FunctionContext context)
        {
            var data = StringHelper.DeserializeFromJson<SyncOperationRequestDto>(input);
            _logger.LogInformation($"SyncOperationB called with SyncId={data.Body.SyncId} CorrelationId={data.CorrelationId}");

            try
            {
                // Do work here

                _logger.LogInformation($"SyncOperationB Success");
            }
            catch (Exception ex)
            {
                return "Fail";
            }

            return nameof(SyncOperationB);
        }
    }
}