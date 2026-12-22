using System.Text.Json;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using HistoryService.Contract;
using HistoryService;

// клиент который читает из очереди то, что туда положил препод
public sealed class HistoryQueueConsumer(IServiceScopeFactory scopes, IConfiguration configuration,
    ILogger<HistoryQueueConsumer> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        var factory = new ConnectionFactory
        {
            HostName = configuration["RabbitMq:Host"] ?? "localhost",
            UserName = configuration["RabbitMq:User"] ?? "skipmaster",
            Password = configuration["RabbitMq:Password"] ?? "skipmaster_dev"
        };
        //брокер может запуститься позже сервера

        while (!ct.IsCancellationRequested)
        {
            try
            {
                await using var connection = await factory.CreateConnectionAsync(ct);
                await using var channel = await connection.CreateChannelAsync(cancellationToken: ct);
                await using var publisher = await connection.CreateChannelAsync(new CreateChannelOptions(true, true), ct);

                await channel.QueueDeclareAsync(QueueNames.HistoryResults, durable: true, exclusive: false,
                    autoDelete: false, arguments: null, cancellationToken: ct);
                // очередь переживает рестарт брокера, 
                // не привязана к одному соединению, 
                // не удалится при отключении последнего консьюмера
                await channel.BasicQosAsync(0, 1, false, ct);
                //брокер не дает консьюмеру больше одного неподтвержденного сообщения за раз
                //0 без ограничений по размеру, 1 - не больше 1 сообщения

                var consumer = new AsyncEventingBasicConsumer(channel);
                // создание консьюмера привязанного к channel
                consumer.ReceivedAsync += async (_, delivery) =>
                // подписка на событие ReceivedAsync, в delivery тело сообщения
                {
                    try
                    {
                        var result = JsonSerializer.Deserialize<AttendanceDecisionResult>(delivery.Body.Span);
                        if (result is null)
                            throw new JsonException("Пустое сообщение истории");
                        
                        await using var scope = scopes.CreateAsyncScope();
                        var repository = scope.ServiceProvider.GetRequiredService<HistoryRepository>();
                        await repository.RecordAsync(result, ct);

                        if (await repository.IsDayReadyAsync(result.SessionId, result.Day, ct))
                        {
                            string queue = $"day-ready-{result.SessionId}";
                            await publisher.QueueDeclareAsync(queue, durable: true, exclusive: false, autoDelete: false, arguments: null, cancellationToken: ct);
                            var body = JsonSerializer.SerializeToUtf8Bytes(new DayReady(result.SessionId, result.Day));
                            var props = new BasicProperties { Persistent = true };
                            await publisher.BasicPublishAsync("", queue, mandatory: true, props, body, ct);
                        }
                        await channel.BasicAckAsync(delivery.DeliveryTag, false, ct);
                        // подтверждает сообщение
                    }
                    catch (Exception error) when (!ct.IsCancellationRequested)
                    {
                        logger.LogError(error, "Не удалось обработать результат преподавателя");
                        await channel.BasicNackAsync(delivery.DeliveryTag, false, true, ct);
                        //отклоняет сообщение не смог обработать, положит обратно
                        await Task.Delay(500, ct);
                    }
                };

                await channel.BasicConsumeAsync(QueueNames.HistoryResults, false, consumer, ct);
                // собственно запускает реальное потребление
                while (channel.IsOpen && publisher.IsOpen && !ct.IsCancellationRequested)
                    await Task.Delay(1000, ct);
                    //между проверками спать секунду
            }

            catch (OperationCanceledException) when (ct.IsCancellationRequested) { break; }
            catch (Exception error)
            {
                logger.LogWarning(error, "Очередь недостурна");
                await Task.Delay(1000, ct);
                //не выходим просто пробуем переподключиться
            }
        }
    }
}