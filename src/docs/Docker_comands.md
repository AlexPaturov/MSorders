# Команды остановки и запуска

Сервисы проекта:

- `orders-postgres` — база данных, контейнер `orders-postgres-container`.
- `orders-container` — приложение, контейнер `orders-container`.

Все команды выполняются из каталога `src/`.

## Общая сеть для локальной проверки с Customers

`Orders` и `Customers` — независимые compose-проекты (`name: orders`, `name: customers`). Для HTTP-вызова `Orders -> Customers` используется внешняя Docker-сеть `orders-customers-net` (только сеть, без общего compose/сборки/БД/volume).

Создать сеть один раз:

```bash
docker network create orders-customers-net
```

Для сквозной проверки сначала запусти `Customers` (см. `Customers/src/docs/Docker_comands.md`), затем `Orders`. В `Orders/src/.env` должен быть:

```env
CUSTOMERS_BASE_URL=http://customers-container:8080
CUSTOMERS_TIMEOUT=2
```

## 1. Остановить только базу

```bash
docker compose -f compose.yaml stop orders-postgres
```

Останавливает контейнер базы. Если приложение запущено, сначала останови приложение, затем базу.

## 2. Запустить только базу

```bash
docker compose -f compose.yaml up -d orders-postgres
```

Запускает ранее остановленный контейнер базы. Приложение остаётся в текущем состоянии.

## 3. Остановить только приложение

```bash
docker compose -f compose.yaml stop orders-container
```

Останавливает контейнер приложения. База продолжает работать.

## 4. Запустить только приложение

```bash
docker compose -f compose.yaml up -d orders-container
```

Запускает ранее остановленный контейнер приложения. База должна быть запущена, иначе healthcheck приложения будет падать.

## 5. Остановить весь проект

```bash
docker compose -f compose.yaml stop
```

Останавливает приложение и базу. Контейнеры, логи и том `orders-postgres-data` сохраняются.

## 6. Запустить весь проект

```bash
docker compose -f compose.yaml up -d
```

Запускает контейнеры приложения и базы.

## Дополнительно

- `start` запускает существующие остановленные контейнеры. Если контейнер удалён, используй `docker compose up -d <service>` или `docker compose up -d` для всего проекта.
- Принудительно пересоздать контейнеры приложения и базы (том `orders-postgres-data` сохраняется):

```bash
docker compose -f compose.yaml up -d --force-recreate orders-container orders-postgres
```

- `docker compose -f compose.yaml down` останавливает и удаляет контейнеры и сеть проекта; том `orders-postgres-data` сохраняется.
- `docker compose -f compose.yaml down -v` удаляет том `orders-postgres-data` вместе с данными.
- Проверка состояния: `docker compose -f compose.yaml ps` или `docker compose -f compose.yaml ps -a`.
- Логи: `docker compose -f compose.yaml logs -f <service>`.
