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

Точный стабильный SDK: **11.0.100**, приложение и тесты: **net11.0 / C# 15**.
Автоматический переход на другую версию SDK и предварительные версии отключены.
Пакет публичных контрактов сохраняет сборку net10.0/C#14 для существующих
потребителей наряду с net11.0/C#15. Совместимый граф Platform сохраняет
EF Core10.0.15/Npgsql10.0.4; `dotnet tool restore` восстанавливает точную версию
EF CLI10.0.15. CI и Docker используют закреплённые образы .NET11.
