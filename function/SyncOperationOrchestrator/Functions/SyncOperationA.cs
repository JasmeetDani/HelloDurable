using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace HelloDurable
{
    public class SyncOperationAActivity
    {
        private readonly ILogger<SyncOperationAActivity> _logger;

        public SyncOperationAActivity(ILogger<SyncOperationAActivity> logger)
        {
            if (logger == null)
                throw new ArgumentNullException(nameof(logger), "Logger cannot be null.");

            _logger = logger;
        }

        [Function(nameof(SyncOperationA))]
        public async Task<string> SyncOperationA([ActivityTrigger] string input, FunctionContext context)
        {
            var data = StringHelper.DeserializeFromJson<SyncOperationRequestDto>(input);
            _logger.LogInformation($"SyncOperationA called with SyncId={data.Body.SyncId} CorrelationId={data.CorrelationId}");

            try
            {
                // Do work here

                _logger.LogInformation($"SyncOperationA Success");
            }
            catch (Exception ex)
            {
                return "Fail";
            }

            return nameof(SyncOperationA);
        }
    }
}