# DKH.ApiManagementService — Документация

## Содержание

| Документ | Описание |
|----------|----------|
| [Архитектура](architecture.md) | Архитектура сервиса и проектные решения |
| [Доменная модель](domain-model.md) | Сущности, объекты-значения, перечисления, доменные события |
| [gRPC API](grpc-api.md) | Методы gRPC-сервисов и контракты |
| [OpenAPI portal](openapi-portal.md) | Маршруты developer portal, OpenAPI документ и размещение |
| [База данных](database.md) | Схема базы данных и миграции |

## Внешняя документация

- [Architecture Docs (EN)](https://github.com/GZDKH/DKH.Architecture/blob/main/en/services/backend/api-management-index.md)
- [Architecture Docs (RU)](https://github.com/GZDKH/DKH.Architecture/blob/main/ru/services/backend/api-management-index.md)

## Среда сборки

Все проекты, включая Contracts 2.0.0, используют SDK **11.0.101**, .NET 11 и C# 15.
Перед обновлением пакета переведите клиентов на .NET 11. Протокол protobuf сохранён.
Публикация использует 2.0.0 из version.json. Для проверки компиляции A7.1
локальная ссылка на проект сохраняет 1.0.0. Целевую платформу развёрнутой DLL проверяйте отдельно.
Команда `dotnet tool restore` восстанавливает EF CLI 11.0.0. Для работы с базой
остаются EF Core 10.0.16 и Npgsql 10.0.4. CI и Docker используют закреплённые образы .NET 11.
