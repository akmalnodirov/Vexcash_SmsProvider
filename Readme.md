Vexcash SMS Notification Service

This is little test sms provider service. This app uses Bird sms provider. The bird provider actually has two api docs, legacy and the new one.
In this app the new api is used. The idea is implementing the realiable sms sender application. I used the folloing appraoches to make it reliable. 
1. Sms stored in sms database, to outbox table, also hisotry at once in a single transaction. 
2. Then we have two background workers one publisher - OutboxPublisher, second is the SmsConsumer. 
3. When the new sms sent to the POST api/sms that after successfully commiting the transaction, outbox signaller notifies the publisher that the new sms exist.
4. signal just wakes up the worker (we use semaprhoe slim for this), and the publisher starts read sms from the outbox table.
5. After reading it from outbox table it will publish the sms to RabbitMQ message broker.
6. Sms consumer job reads that publishing messages from the ques and tries to send it to Bird sms povider.

There is also implemented a webhook, that bird sms provider will send a request to update the message state. This is high level description of how our app works now. 
Here is the detailed information:

Projects

Vexcash.Domain				- Entities and business rules: SmsMessage state transitions, SmsTemplate placeholder validation, value objects
Vexcash.Application			- Use cases (SmsService) and interfaces for repositories, provider and outbox
Vexcash.Infrastructure		- EF Core / PostgreSQL, RabbitMQ, outbox, Bird client, background services
Vexcash.Api					- Controllers, API-key authentication, validation, error mapping
Vexcash.UnitTests 
Vexcash.IntegrationTests	- Domain tests, Bird adapter tests, PostgreSQL-backed tests



Running locally

1. Start PostgreSQL and RabbitMQ: docker compose up -d
2. Create the database: dotnet ef database update --project Vexcash.Infrastructure --startup-project Vexcash.Api
3. Make sure appsettings.Development.json there and fields have values filled. 
4. Run the project.

For testing purposes this app also has demo seeders:


SMS Templates			ID
Payment Reminder		00000000-0000-0000-0000-000000000001
Overdue Payment Notice	00000000-0000-0000-0000-000000000002
Termination Notice		00000000-0000-0000-0000-000000000003


Customer		Credits
Anna Meyer		000123, 000124
Jonas Weber		000125
Lena Fischer	000126


Testing flow:

All requests are in Vexcash.Api/Vexcash.Api.http and use the header X-Api-Key: local-development-key.

1. Find the credit: GET /api/credits/lookup?creditNumber=000123 returns the credit id.

2. Send the SMS: POST /api/sms with Idempotency-Key: (any unique value) and 
body { "creditId": "...", "templateId": "00000000-0000-0000-0000-000000000001" }. 
Expect 202 with the SMS id.

3. Check the status: GET /api/sms/{id}.
Submitted / AwaitingDelivery with a providerMessageId means Bird accepted it.
Failed means Bird rejected it. The reason is in LastErrorCode / LastErrorMessage.


4. Idempotency:
Repeat step 2 with the same key and body. You get the same id and no second SMS.
Use the same key with template ...0002. You get 409.


5. Not found: GET /api/sms/{random-guid} returns 404.


6.Delivery webhook:
Expose the API publicly, for example with a Visual Studio dev tunnel.
Register https://<public-url>/api/webhooks/bird in Bird under Developers → Webhooks, with the sms.* events.
After delivery, GET /api/sms/{id} shows Delivered.


Api controllers use x-api-key, it is setup in appsettings.Development.json

I pushed all values including appsettings.Development.json except bird's test api key intentionally for testing purposes

I did not write much tests intentionally, It could take a time.