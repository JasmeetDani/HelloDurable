using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace HelloDurable
{
    public class SyncOperationCActivity
    {
        private readonly ILogger<SyncOperationCActivity> _logger;

        public SyncOperationCActivity(ILogger<SyncOperationCActivity> logger)
        {
            if (logger == null)
                throw new ArgumentNullException(nameof(logger), "Logger cannot be null.");

            _logger = logger;
        }

        [Function(nameof(SyncOperationC))]
        public async Task<string> SyncOperationC([ActivityTrigger] string input, FunctionContext context)
        {
            var data = StringHelper.DeserializeFromJson<SyncOperationRequestDto>(input);
            _logger.LogInformation($"SyncOperationC called with SyncId={data.Body.SyncId} CorrelationId={data.CorrelationId}");

            try
            {
                // Do work here

                _logger.LogInformation($"SyncOperationC Success");
            }
            catch (Exception ex)
            {
                return "Fail";
            }

            return nameof(SyncOperationC);
        }
    }
}