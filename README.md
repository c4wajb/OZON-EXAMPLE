# warehouse-platform

Два микросервиса на .NET 10: остатки склада и заказы. Между собой общаются через gRPC (синхронно)
и Kafka (асинхронно). Состояние в PostgreSQL, горячие чтения остатков кэшируются в Redis.

## Сервисы

- **Warehouse.Inventory** — gRPC-сервис остатков SKU по складам, резервы под заказы,
  консьюмер `orders.events`.
- **Warehouse.Orders** — REST API заказов, gRPC-клиент к Inventory, transactional outbox.
- **Warehouse.Contracts** — `.proto` и integration events.
- **Warehouse.Shared** — обвязка Kafka, outbox, OpenTelemetry.

## Как это работает

```
   HTTP            gRPC
 ────────► Orders ──────► Inventory
              │              ▲
        outbox│              │ orders.events
              ▼              │
          Postgres ──► Kafka ┘
```

1. `POST /orders` — Orders дёргает `Inventory.Reserve`.
2. Если резерв взят, заказ и событие `OrderPlaced` пишутся одной транзакцией (outbox).
3. Фоновый диспетчер разгребает outbox и шлёт события в Kafka.
4. `POST /orders/{id}/cancel` кладёт в outbox `OrderCancelled`, Inventory читает его из Kafka
   и снимает резерв.

## Заметки по реализации

- Резерв идемпотентен: PK таблицы `reservations` — это id заказа. Повторный `Reserve` вернёт тот же
  результат, повторный `Release` вернёт `false`. Так переживаются ретраи gRPC и дубли из Kafka.
- Конкурентные резервы одного SKU ловятся оптимистической блокировкой по `xmin`, дальше три попытки.
- Outbox читается через `FOR UPDATE SKIP LOCKED`, так что диспетчер можно масштабировать репликами.
  Строгого порядка между репликами нет — поэтому обработчики идемпотентны.
- Оффсет в Kafka коммитится после обработчика. То, что обработчик не переварил, уезжает
  в `orders.events.dlq`, чтобы одно сообщение не застопорило партицию.
- Redis падает — сервис работает, просто мимо кэша. TTL 30 секунд, инвалидация на записи.
- Нехватка остатка — это не ошибка транспорта: в gRPC это `reserved = false`, в REST — `409`
  с `problem+json`.
- OTLP-экспортёры включаются только если задан `OTEL_EXPORTER_OTLP_ENDPOINT`.
- Пробы: `/health/live` без зависимостей, `/health/ready` проверяет БД.

## Запуск

```bash
docker compose up --build
```

- Orders — http://localhost:8090, OpenAPI на `/openapi/v1.json`
- Inventory — gRPC `localhost:8081`, health `localhost:8080`

Если хочется гонять сервисы из IDE, поднимаем только инфраструктуру:

```bash
docker compose up -d postgres redis kafka kafka-topics
```

Порты на хосте нестандартные (Postgres `5433`, Redis `6380`, Kafka `29092`), чтобы не драться
с локально установленными. `appsettings.json` уже под них настроены.

Схема накатывается миграциями на старте (`Database:AutoMigrate`). В проде так делать не надо —
там это отдельный шаг деплоя.

## Примеры

```bash
curl -X POST http://localhost:8090/orders \
  -H 'Content-Type: application/json' \
  -d '{"warehouseId":"dc-msk-fresh-1","sku":"MILK-1L","quantity":2}'
```

```bash
curl -X POST http://localhost:8090/orders/{id}/cancel
```

Тестовые остатки заводит миграция: `MILK-1L` и `BREAD-500G` на `dc-msk-fresh-1`,
`MILK-1L` на `dc-spb-fresh-2`.

## Тесты

```bash
dotnet test
```

Инварианты домена и сценарии `OrderService`, включая откат резерва, если заказ не удалось записать.
