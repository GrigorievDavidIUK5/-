# Комплект диаграмм NetIncident

Все диаграммы экспортированы в PNG для пояснительной записки и в SVG для масштабируемого просмотра. Файлы `.drawio` открываются в diagrams.net (draw.io) и доступны для редактирования.

| Диаграмма | PNG | SVG | Отдельный draw.io |
|---|---|---|---|
| Концептуальная ER-модель | `er_conceptual.png` | `er_conceptual.svg` | `NetIncident_ER_Conceptual.drawio` |
| Логическая ER-модель | `er_logical.png` | `er_logical.svg` | `NetIncident_ER_Logical.drawio` |
| Физическая модель БД | `er_physical.png` | `er_physical.svg` | `NetIncident_ER_Physical.drawio` |
| Архитектура | `architecture.png` | `architecture.svg` | `NetIncident_Architecture.drawio` |
| Варианты использования | `use_case.png` | `use_case.svg` | `NetIncident_UseCase.drawio` |
| Деятельность / workflow | `activity.png` | `activity.svg` | `NetIncident_Activity.drawio` |
| Состояния обращения | `state.png` | `state.svg` | `NetIncident_State.drawio` |
| Последовательность | `sequence.png` | `sequence.svg` | `NetIncident_Sequence.drawio` |

## Многостраничные файлы

- `NetIncident_ER.drawio` — три страницы: концептуальная, логическая и физическая модели БД.
- `NetIncident_All.drawio` — полный комплект из восьми страниц: три ER-модели, архитектура, варианты использования, деятельность, состояния и последовательность.

Исходники Graphviz находятся в `sources/*.dot`. Чтобы повторно сформировать редактируемые диаграммы, из корня проекта выполните:

```bash
python docs/diagrams/sources/generate_er_drawio.py
node docs/diagrams/sources/generate_drawio.js
python docs/diagrams/sources/generate_all_drawio.py
```

Первый скрипт создаёт три ER-модели, второй — пять UML/process-схем, третий собирает общий восьмистраничный draw.io. PNG/SVG можно использовать в пояснительной записке; draw.io-файлы — для последующего редактирования. Для повторного рендеринга картинок используйте Graphviz `dot -Tpng` и `dot -Tsvg` с соответствующим файлом `sources/*.dot`.


## Оформление диаграмм

Все восемь диаграмм приведены к чёрно-белому оформлению: белый фон и заливка, чёрные контуры, подписи и линии. Связи во всех диаграммах Draw.io используют ортогональную трассировку (повороты под 90 градусов). PNG и SVG сформированы из обновлённых исходников Graphviz; редактируемые версии Draw.io находятся рядом.
