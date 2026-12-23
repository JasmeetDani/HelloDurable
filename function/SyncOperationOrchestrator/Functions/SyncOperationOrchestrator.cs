using Microsoft.Azure.Functions.Worker;
using Microsoft.DurableTask;

namespace HelloDurable
{
    // Implementation is adopted from Microsoft Durable functions orchestration example
    public class SyncOperationOrchestrator
    {
        [Function(nameof(SyncOperationOrchestrator))]
        public async Task<List<string>> RunOrchestrator([OrchestrationTrigger] TaskOrchestrationContext context)
        {
            var outputs = new List<string>();

            var rawInput = context.GetInput<SyncOperationRequestDto>();
            var serializedInput = StringHelper.SerializeToJson<SyncOperationRequestDto>(rawInput);

            string[] activities = new string[] {
                "SyncOperationA",
                "SyncOperationB",
                "SyncOperationC",
                "SyncOperationD"
            };

            int i = 0;
            if (!string.IsNullOrWhiteSpace(rawInput.StartActivity))
            {
                i = Array.IndexOf(activities, rawInput.StartActivity);
                if (i == -1)
                {
                    throw new ArgumentException($"Invalid StartActivity: {rawInput.StartActivity}. Must be one of: {string.Join(", ", activities)}");
                }
            }

            for (; i < activities.Length; i++)
            {
                var ret = await context.CallActivityAsync<string>(activities[i], serializedInput);

                // We return "Fail" from the activity which errored out to abort the orchestration to avoid any reexecutions of the given activity
                if (ret.Equals("Fail"))
                    return outputs;

                outputs.Add(ret);
            }

            return outputs;
        }
    }
}