# Запуск LogHub (ЛР 5 и ЛР 6)

```
dotnet build LogHub/LogHub.sln
dotnet test  LogHub/LogHub.sln
```

## Профили (ЛР 5)

Папка `LogHub/samples/demo` содержит `loghub.config` и три профиля в `profiles/`.
Перейдите в неё и запустите (путь к входному файлу указывается относительно текущей папки):

```
cd LogHub/samples/demo
dotnet run --project ../../LogHub -- ../input.log
```

Смена поведения без перекомпиляции — правка единственной строки `profile=console` в `loghub.config`
(`console`, `file`, `prometheus`) и новый запуск. Профиль `prometheus` читает метрики:

```
dotnet run --project ../../LogHub -- ../metrics.prom
```

Явные ключи в `loghub.config` сильнее профиля; без файла действуют значения по умолчанию
(`sink=console`, `format=plain`, `minSeverity=Info`, `source=text`).

## Граф зависимостей сервисов (ЛР 6)

```
dotnet run --project LogHub/LogHub -- --deps
```
