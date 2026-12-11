# HelpDesk — учёт заявок на ремонт оборудования

Учебный проект: трёхуровневое WPF-приложение на C# с бизнес-логикой, доступом к данным через EF Core + Npgsql и базой PostgreSQL.

**Репозиторий:** <https://github.com/Horyachi/HelpDesk>

## Состав решения

| Проект | Назначение |
|---|---|
| `HelpDesk.Core` | Доменные модели, перечисления `Priority`/`Status`, исключения `DomainException`/`NotFoundException`, `SlaCalculator`, `StatusTransitionValidator`, `IClock`, интерфейсы репозиториев и `TicketService`. |
| `HelpDesk.Data` | `DBContext` (EF Core + Npgsql), репозитории `TicketRepository`, `EmployeeRepository`, `EquipmentRepository`. |
| `HelpDesk` | WPF-интерфейс: главное окно, создание заявки, карточка заявки, справочники, отчёты. |
| `HelpDesk.Tests.Unit` | 43 модульных теста xUnit на fake-заглушках, без обращения к PostgreSQL. |

## Требования

- Windows 10/11;
- .NET SDK 10.0 (проект собирается также в Visual Studio 2022/2026);
- PostgreSQL 15+ (проверено на PostgreSQL 18.6);
- pgAdmin, psql или DBeaver — для развёртывания БД.

## Развёртывание базы данных

1. Создайте базу данных `HelpDeskDB`:

   ```sql
   CREATE DATABASE "HelpDeskDB";
   ```

2. Выполните скрипт схемы:

   ```powershell
   psql -U postgres -d HelpDeskDB -f schema.sql
   ```

3. Загрузите тестовые данные:

   ```powershell
   psql -U postgres -d HelpDeskDB -f seed.sql
   ```

Скрипты можно запускать повторно: `schema.sql` пересоздаёт таблицы, `seed.sql` очищает данные и загружает их заново.

## Настройка строки подключения

Пароль не хранится в репозитории. Скопируйте пример:

```powershell
Copy-Item "HelpDesk\HelpDesk\HelpDesk\appsettings.example.json" `
          "HelpDesk\HelpDesk\HelpDesk\appsettings.Development.json"
```

и укажите свой пароль PostgreSQL в `appsettings.Development.json`. Файл `appsettings.Development.json` исключён из Git через `.gitignore`.

## Сборка и запуск

```powershell
# сборка
dotnet build "HelpDesk\HelpDesk\HelpDesk.sln"

# запуск WPF-приложения
dotnet run --project "HelpDesk\HelpDesk\HelpDesk\HelpDesk.csproj"
```

Также можно открыть `HelpDesk\HelpDesk\HelpDesk.sln` в Visual Studio.

## Модульные тесты

```powershell
dotnet test "HelpDesk\HelpDesk\HelpDesk.Tests.Unit\HelpDesk.Tests.Unit.csproj"
```

Ожидаемый результат: **43 теста, 0 ошибок, 0 пропущено**.

Тесты детерминированы: время подменяется через `FakeClock`, репозитории — через in-memory fake-заглушки. База данных и UI в unit-тестах не используются.

## Структура репозитория

```text
.
├── HelpDesk/                 # решение Visual Studio
│   └── HelpDesk/
│       ├── HelpDesk.sln
│       ├── HelpDesk.slnx
│       ├── HelpDesk.Core/
│       ├── HelpDesk.Data/
│       ├── HelpDesk.Tests.Unit/
│       └── HelpDesk/         # WPF UI
├── docs/                     # отчёт, приложения, ER-диаграмма
├── schema.sql                # схема БД
├── seed.sql                  # тестовые данные
├── .gitignore
└── README.md
```

## Ветки и разделение работы

В репозитории три ветки — по частям задания:

| Ветка | Часть | Коммит | Автор | Что внутри |
|---|---|---|---|---|
| `a` | Part A | `76e9233` | Horyachi | приложение, схема БД, UI, `HelpDesk.Core`, `HelpDesk.Data` |
| `b` | Part B | `2cdb7bb` | ProSHKUY | отладка B1–B5, исправление `NullReferenceException` и расчёта SLA |
| `c` | Part C | текущий коммит ветки `c` | Horyachi | unit-тесты (43), тест-план, отчёт, документация и финальный дизайн |

Ветка `c` — основная (default) и содержит полный проект. Ветки `a` и `b` показывают состояние проекта на соответствующих этапах.

`ProSHKUY` добавлен в **Settings → Collaborators** с правами **Write**; приглашение принято.

## Основные проверенные сценарии

- создание заявки со статусом `New` и записью в `ticket_status_history`;
- назначение исполнителя;
- допустимые переходы статусов и запрет недопустимых;
- добавление комментариев;
- расчёт SLA: `Critical` — 4 ч, `High` — 8 ч, `Normal` — 24 ч, `Low` — 72 ч;
- подсветка и список просроченных заявок;
- статистика по статусам и среднее время решения;
- мягкое удаление сотрудников и оборудования (`is_deleted`);
- запрет удаления сотрудника с незакрытыми назначенными заявками.

## Отчёт и документы

В папке `docs/` размещены:

- `Отчет тестирования приложения.docx` — итоговый отчёт;
- `Презентация HelpDesk.pptx` — презентация для защиты (10 слайдов);
- `7_Разработка клиент-серверного приложения.docx` — задание;
- `7_ПРИЛОЖЕНИЯ А,Б.docx` — приложения А и Б;
- `Сокращённое задание по тестированию.docx` — сокращённое задание;
- `erd_kolchin_02.02.vsdx` — ER-диаграмма.
