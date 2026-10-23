# Activity Diagram для UC-05 «Редагувати або видалити завдання»

```mermaid
flowchart TD
    Start([Початок UC-05]) --> OpenList[1. Відкрити список завдань]
    OpenList --> SelectTask[2. Обрати потрібне завдання]
    SelectTask --> ChooseAction{3. Яка дія обрана?}
    
    ChooseAction -- Видалити (A1) --> DeleteTask[Видалити завдання]
    DeleteTask --> RemoveFromList[Вилучити зі списку] --> EndSuccess([Успішне завершення])
    
    ChooseAction -- Редагувати --> ShowData[4. Відобразити поточні дані]
    ShowData --> ModifyData[5. Змінити назву, предмет або дедлайн]
    ModifyData --> Submit[6. Натиснути кнопку Зберегти]
    
    Submit --> CheckData{7. Введені дані коректні?}
    
    CheckData -- Ні (A2) --> ShowError[Повідомити про помилку]
    ShowError --> ModifyData
    
    CheckData -- Скасовано (A3) --> EndCancel([Скасувати зміни])
    
    CheckData -- Так --> SaveChanges[8. Зберегти зміни]
    SaveChanges --> UpdateList[9. Оновити відображення у списку]
    UpdateList --> EndSuccess