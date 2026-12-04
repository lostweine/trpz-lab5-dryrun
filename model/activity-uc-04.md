# Індивідуальна Activity Diagram: UC-04 «Переглянути та відсортувати список завдань»
**Виконав**: Касян Владислав (Група ТР-43)

```mermaid
flowchart TD
    Start([Початок UC-04]) --> Step1[1. Відкрити сторінку зі списком завдань]
    Step1 --> Step2[2. Завантажити перелік завдань користувача]
    Step2 --> CheckEmpty{Список завдань порожній?}

    CheckEmpty -- Так (A1) --> ShowEmpty[Відобразити повідомлення «Завдань поки немає»]
    ShowEmpty --> SuggestCreate[Запропонувати додати нове завдання (UC-02)]
    SuggestCreate --> EndEmpty([Завершення: порожній список])

    CheckEmpty -- Ні --> DefaultSort[Відсортувати за найближчою датою дедлайну]
    DefaultSort --> RenderList[Відобразити список завдань на екрані]
    RenderList --> AskFilter{3. Обрати фільтр або інше сортування?}

    AskFilter -- Ні --> EndSuccess([Успішне завершення])

    AskFilter -- Так --> ApplyFilter[4. Відфільтрувати за предметом / пересортувати]
    ApplyFilter --> CheckFound{Знайдено відповідні завдання?}

    CheckFound -- Ні (A2) --> ShowNotFound[Відобразити «За обраним фільтром завдань не знайдено»]
    ShowNotFound --> EndNotFound([Завершення: нічого не знайдено])

    CheckFound -- Так --> RenderList