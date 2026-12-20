# cut-app

Веб-приложение для подготовки карт распила досок и листовых материалов (фанера, OSB, ЛДСП и т.п.).
Размеры — в миллиметрах.

## Возможности

- **Распил досок** — 1D-раскрой с учётом толщины пропила, библиотекой типовых сечений (`Cut.Web/wwwroot/plank-lib.xml`) и расчётом объёма.
- **Распил листов** — 2D-раскрой листов рядами и подлистами, с опциональным поворотом деталей, SVG-визуализацией карты, сводной таблицей и списком негабаритных деталей.
- Импорт CSV (разделители `,` или `;`, кавычки, BOM, пустые строки, проверка ошибок по строкам).

## Форматы CSV

Доски: `Width,Height,Name,Length,Qty`

Листы: `Width,Length,Name,Qty`

## Запуск

```bash
dotnet run --project Cut.Web
```

## Тесты

```bash
dotnet test
```

## Версия

Версия приложения задаётся в одном месте — `Directory.Build.props` (`<Version>`).
Она отображается в подвале страниц и используется в тегах Docker-образов.

## Docker

Образы публикуются в GitHub Container Registry (`ghcr.io`):

Workflow `Docker Image CI` собирает multi-arch образ (manifest list) для
`linux/amd64` и `linux/arm64` и публикует теги:

```text
ghcr.io/tall-r/cut-app:1.0.0
ghcr.io/tall-r/cut-app:latest
```

Сборка локально:

```bash
VERSION=$(sed -n 's:.*<Version>\(.*\)</Version>.*:\1:p' Directory.Build.props | head -n 1)
docker build -f docker/Dockerfile --build-arg APP_VERSION="$VERSION" -t cut-app:"$VERSION" -t cut-app:latest .
docker run --rm -p 8080:80 cut-app:"$VERSION"
```
