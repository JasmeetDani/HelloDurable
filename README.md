# Local Development with the Service Bus Emulator

Reference: [Test locally with the Service Bus emulator](https://learn.microsoft.com/en-us/azure/service-bus-messaging/test-locally-with-service-bus-emulator?tabs=docker-linux-container)

## 1. Configure `local.settings.json`

```json
{
  "IsEncrypted": false,
  "Values": {
    "AzureWebJobsStorage": "UseDevelopmentStorage=true",
    "FUNCTIONS_WORKER_RUNTIME": "dotnet-isolated",
    "AzureWebJobsDashboard": "UseDevelopmentStorage=true",
    "ServiceBusConnection": "Endpoint=sb://localhost:5672;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=SAS_KEY_VALUE;UseDevelopmentEmulator=true;",
    "SyncPersonServiceBusQueueName": "queue.1"
  }
}
```

## 2. Start the emulator

From the `/function/SyncOperationOrchestrator` folder, run:

```bash
docker compose -f ./docker-compose.yaml up -d
```

Once the steps succeed, check if the containers are running using:
```
docker ps
```
![](image.png)

## 3. Send a test message

With the function app running, send the following request from Postman:

```http
POST http://localhost:7125/api/sync-operation/send
```

```json
{ "syncId": "test-1", "start": "SyncOperationC", "forceDeadLetter": false }
```

| Field             | Required | Description                                                     |
| ----------------- | -------- | --------------------------------------------------------------- |
| `syncId`          | Yes      | Identifier for the sync operation.                              |
| `start`           | No       | First activity to run. Blank defaults to `SyncOperationA`.      |
| `forceDeadLetter` | No       | Set to `true` to exercise the dead-letter path.                 |
| `correlationId`   | No       | Optional correlation identifier.                                |

## 4. Tear down the emulator

```bash
docker compose -f ./docker-compose.yaml down
```
