using HelloDurable;
using Microsoft.DurableTask;
using Microsoft.Extensions.Logging;
using Moq;

namespace SyncOperationOrchestratorTests
{
    [TestClass]
    public class SyncOperationOrchestratorTests
    {
        private string[] activities = new string[]
        {
            "SyncOperationA",
            "SyncOperationB",
            "SyncOperationC",
            "SyncOperationD"
        };

        public class FakeOchestrationContext : TaskOrchestrationContext
        {
            public override TaskName Name => throw new NotImplementedException();

            public override string InstanceId => throw new NotImplementedException();

            public override ParentOrchestrationInstance? Parent => throw new NotImplementedException();

            public override DateTime CurrentUtcDateTime => throw new NotImplementedException();

            public override bool IsReplaying => throw new NotImplementedException();

            protected override ILoggerFactory LoggerFactory => throw new NotImplementedException();

            public override Task<TResult> CallActivityAsync<TResult>(TaskName name, object? input = null, TaskOptions? options = null)
            {
                // Suppress nullable warning by using the null-forgiving operator
                return Task.FromResult(default(TResult)!);
            }

            public override Task<TResult> CallSubOrchestratorAsync<TResult>(TaskName orchestratorName, object? input = null, TaskOptions? options = null)
            {
                throw new NotImplementedException();
            }

            public override void ContinueAsNew(object? newInput = null, bool preserveUnprocessedEvents = true)
            {
                throw new NotImplementedException();
            }

            public override Task CreateTimer(DateTime fireAt, CancellationToken cancellationToken)
            {
                throw new NotImplementedException();
            }

            public override T? GetInput<T>() where T : default
            {
                return default;
            }

            public override Guid NewGuid()
            {
                throw new NotImplementedException();
            }

            public override void SendEvent(string instanceId, string eventName, object payload)
            {
                throw new NotImplementedException();
            }

            public override void SetCustomStatus(object? customStatus)
            {
                throw new NotImplementedException();
            }

            public override Task<T> WaitForExternalEvent<T>(string eventName, CancellationToken cancellationToken = default)
            {
                throw new NotImplementedException();
            }
        }

        [TestMethod]
        public async Task RunOrchestrator_CallsAllFourActivities_InOrder()
        {
            var sequence = new List<string>();

            var dto = new SyncOperationRequestDto
            {
                // Ensure orchestration starts at beginning
                StartActivity = string.Empty
            };

            var ctxMock = new Mock<FakeOchestrationContext>();
            ctxMock.Setup(c => c.GetInput<SyncOperationRequestDto>()).Returns(dto);

            // Capture calls in order and return the activity name as the activity result
            ctxMock
                .Setup(c => c.CallActivityAsync<string>(
                    It.IsAny<TaskName>(),
                    It.IsAny<object>(),
                    It.IsAny<TaskOptions>()))
                .Callback((TaskName name, object? arg, TaskOptions? options) => sequence.Add(name.ToString()))
                .Returns((TaskName name, object? arg, TaskOptions? options) => Task.FromResult(name.ToString()));

            var orchestrator = new SyncOperationOrchestrator();

            // Act
            var result = await orchestrator.RunOrchestrator(ctxMock.Object);

            // Assert - activities called in expected order
            CollectionAssert.AreEqual(activities, sequence.ToArray());

            // Assert - orchestrator returned the activity results in order
            CollectionAssert.AreEqual(new List<string>(activities), result);

            // Ensure exactly four activity calls happened
            ctxMock.Verify(c => c.CallActivityAsync<string>(It.IsAny<TaskName>(), It.IsAny<object>(), It.IsAny<TaskOptions>()), Times.Exactly(4));
        }

        [TestMethod]
        public async Task RunOrchestrator_DoesNotExecuteThirdActivityAndBeyondIfSecondActivityThrowsException()
        {
            var sequence = new List<string>();

            var dto = new SyncOperationRequestDto
            {
                // Ensure orchestration starts at beginning
                StartActivity = string.Empty
            };

            var ctxMock = new Mock<FakeOchestrationContext>();
            ctxMock.Setup(c => c.GetInput<SyncOperationRequestDto>()).Returns(dto);

            // Capture calls in order and return the activity name as the activity result
            ctxMock
                .Setup(c => c.CallActivityAsync<string>(
                    It.IsAny<TaskName>(),
                    It.IsAny<object>(),
                    It.IsAny<TaskOptions>()))
                .Callback((TaskName name, object? arg, TaskOptions? options) => sequence.Add(name.ToString()))
                .Returns((TaskName name, object? arg, TaskOptions? options) =>
                {
                    if (name.ToString() == "SyncOperationB")
                    {
                        return Task.FromResult("Fail");
                    }
                    return Task.FromResult(name.ToString());
                });

            var orchestrator = new SyncOperationOrchestrator();

            // Act
            var result = await orchestrator.RunOrchestrator(ctxMock.Object);

            // Assert - activities called in expected order
            CollectionAssert.AreEqual(new string[]
            {
                activities[0],
                activities[1]
            }, sequence.ToArray());

            // Assert - orchestrator returned the activity results in order
            CollectionAssert.AreEqual(new List<string>(new string[]
            {
                activities[0],
            }), result);

            // Ensure exactly two activity calls happened
            ctxMock.Verify(c => c.CallActivityAsync<string>(It.IsAny<TaskName>(), It.IsAny<object>(), It.IsAny<TaskOptions>()), Times.Exactly(2));
        }

        [TestMethod]
        public async Task RunOrchestrator_StartsAtThirdActivity()
        {
            var sequence = new List<string>();

            var dto = new SyncOperationRequestDto
            {
                // Ensure orchestration starts at beginning
                StartActivity = activities[2]
            };

            var ctxMock = new Mock<FakeOchestrationContext>();
            ctxMock.Setup(c => c.GetInput<SyncOperationRequestDto>()).Returns(dto);

            // Capture calls in order and return the activity name as the activity result
            ctxMock
                .Setup(c => c.CallActivityAsync<string>(
                    It.IsAny<TaskName>(),
                    It.IsAny<object>(),
                    It.IsAny<TaskOptions>()))
                .Callback((TaskName name, object? arg, TaskOptions? options) => sequence.Add(name.ToString()))
                .Returns((TaskName name, object? arg, TaskOptions? options) =>
                {
                    if (name.ToString() == "RetrieveLatestNoticeByPersonId")
                    {
                        return Task.FromResult("Fail");
                    }
                    return Task.FromResult(name.ToString());
                });

            var orchestrator = new SyncOperationOrchestrator();

            // Act
            var result = await orchestrator.RunOrchestrator(ctxMock.Object);

            // Assert - activities called in expected order
            CollectionAssert.AreEqual(new string[]
            {
                activities[2],
                activities[3]
            }, sequence.ToArray());

            // Assert - orchestrator returned the activity results in order
            CollectionAssert.AreEqual(new List<string>(new string[]
            {
                activities[2],
                activities[3]
            }), result);

            // Ensure exactly two activity calls happened
            ctxMock.Verify(c => c.CallActivityAsync<string>(It.IsAny<TaskName>(), It.IsAny<object>(), It.IsAny<TaskOptions>()), Times.Exactly(2));
        }
    }
}