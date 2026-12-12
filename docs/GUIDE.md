# GUIDE — AILOT. Как запустить и проверить

Версия 1.0 · 2026-12-11.

## Требования

- .NET SDK 10
- PostgreSQL 17 (локальная служба `127.0.0.1:5432`)

## Разработка

```
dotnet build AILOT.slnx
ASPNETCORE_ENVIRONMENT=Development dotnet run --project src/Ailot.Web
```

`/health` показывает, видит ли приложение базу. Без `ASPNETCORE_ENVIRONMENT=Development`
приложение поднимается в Production, и user-secrets не читаются.

Строка подключения и учётная запись владельца — `dotnet user-secrets` проекта `Ailot.Web`
(значения — в карте секретов, раздел AILOT). Тестовая база берётся из переменной
`AILOT_TEST_DB`.

## Настройки сценария анализа

Значения по умолчанию и смысл ключей — `docs/ARCHITECTURE.md` §8. Разработка:

```
dotnet user-secrets set "Analysis:PreviewTemplate" "https://image.thum.io/get/width/400/crop/250/{url}" --project src/Ailot.Web
dotnet user-secrets set "Search:ApiKey" "<ключ Brave Search>" --project src/Ailot.Web
dotnet user-secrets set "Ai:Token" "<токен шлюза ai.glazov.tech>" --project src/Ailot.Web
```

Токен шлюза — в хранилище секретов `.secrets/GLAZOV.STRION/ai.env`, ключ `STRION_AI_TOKEN`
(тот же шлюз для всех служб владельца). Без ключа поиска и токена ИИ сценарий работает
честно: показывает «источник не настроен», а не выдуманный результат.

Локальный шлюз для разработки — LM Studio или Ollama с OpenAI-совместимым адресом
(`http://127.0.0.1:1234/v1`): токен можно поставить произвольным (`local`), если сервер его
не проверяет. Для моделей с «рассуждением» задайте `Ai:ReasoningEffort=none` — иначе модель
тратит бюджет ответа на скрытые рассуждения и возвращает пустой `content`.

Предварительный поиск по названию и ИНН на узле идёт через `Search:Provider=onecont` —
открытую страницу поиска компаний 1cont; ключ Brave (`Search:ApiKey`) добавляет
обзоры и отзывы на основном этапе. Провайдер — настройка, сценарий от неё не зависит.

Сервер: те же ключи — переменными окружения службы (`Analysis__…`, `Search__ApiKey`,
`Ai__Address`, `Ai__Token`, `Ai__Model`), кладёт DEVOPS при выкладке.

## Тесты

```
$env:AILOT_TEST_DB = "<строка к базе ailot_test>"
dotnet test AILOT.slnx
```

Тесты инфраструктуры идут на реальном PostgreSQL (не InMemory).

## Схема базы данных

Схема меняется только миграцией; после обновления кода — применить её:

```
dotnet ef database update --project src/Ailot.Infrastructure --startup-project src/Ailot.Web
```

Стартовая миграция на тестовой базе уже накатана; после `git pull` с новой миграцией её
накатывают и на `ailot_test`, и на `ailot`. Миграции руками не правятся.

## Выкладка

```
powershell -File deploy/deploy.ps1
```

Скрипт публикует `Ailot.Web`, заливает на узел `GLAZOV.VPS`, подменяет релиз и перезапускает
службу; провал `/health` — автоматический откат. Нужен ключ `~/.ssh/glazov_vps_ed25519`.

## Что пока не сделано

- Экран правки настроек анализа в консоли: настройки пока только конфигурацией;
  хранение настроек в БД — отдельная карточка.
- Прототип `/Test` остаётся в коде до приёмки реального сценария; после приёмки его страницы
  удаляются.
