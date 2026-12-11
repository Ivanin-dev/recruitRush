# Аналитика

Сервис: **Unity Analytics** (`com.unity.services.analytics` 6.3.0). Весь код идёт через `Scripts/Core/Analytics.cs`, поэтому сменить сервис можно в одном файле.

При первом запуске игра спрашивает согласие (окно `Prefabs/UI/Consent.prefab`), потом его можно изменить тумблером STATS в настройках. Без согласия SDK не отправляет ничего. В редакторе и dev-сборке события видны в консоли с меткой `[ANALYTICS]`.

Нажав YES в редакторе, вы отправите тестовые события в production-окружение Dashboard.

## Почему не Firebase

| | Unity Analytics | Firebase Analytics |
|---|---|---|
| Настройка | проект уже привязан к Unity Cloud | проект в Google, файл `google-services.json` |
| Установка | один пакет | SDK из архива и менеджер Android-зависимостей |
| Соседство с AdMob | не пересекаются | общие зависимости, версии нужно согласовывать |
| Что в плюс | всё внутри Unity | связка с AdMob и Google Ads, Crashlytics |

Про Firebase здесь по общим знаниям, документацию заново не проверял. **Если разработчик рекламы уже использует Firebase, стоит переехать на него.**

## Что сделать в Unity Dashboard

1. Открыть cloud.unity.com, проект RecruitRush, раздел Analytics и принять условия.
2. В Event Manager создать события из таблицы (Add New → Custom Event) и включить каждое. События, которых там нет, отклоняются.
3. Для тестов использовать отдельное окружение, потом скопировать схемы в production.

| Событие | Параметры (тип) | Когда |
|---|---|---|
| `levelStart` | `levelNumber` int, `failsInRow` int | нажали PLAY |
| `levelWin` | `levelNumber` int, `durationSec` int, `squadSize` int | босс убит |
| `levelLose` | `levelNumber` int, `durationSec` int, `stage` string, `progressPercent` int | отряд погиб |
| `levelRestart` | `levelNumber` int | RESTART из паузы |
| `tutorialStep` | `lesson` string, `byPlayer` bool | урок пройден; `false` значит отпустил по таймауту |
| `shopOpen` | `levelNumber` int | открыли магазин |
| `shopBuy` | `itemId` string, `price` int | купили скин или карту |
| `upgradeBuy` | `upgradeName` string, `upgradeRank` int | купили улучшение в лобби |
| `adButton` | `placement` string | нажали кнопку рекламы |
| `adResult` | `placement` string, `watched` bool | реклама закрылась |

Значения:
- `stage`: `march`, `defense`, `final`, `boss`. Для босса `progressPercent` — сколько здоровья у него отняли.
- `lesson`: `Swipe`, `Gates`, `Crates`, `Shockwave`, `Barrier`. Урок, который не понадобился (игрок уже стоял где надо), тоже считается пройденным.
- `upgradeName`: `Squad`, `Damage`, `FireRate`. `placement`: `result_double`.

Особенности: `adButton` и `adResult` в релизе появятся только когда подключён провайдер рекламы (без него кнопка скрыта). События до конца инициализации SDK (первые секунды после запуска на медленной сети) теряются.

## Согласие и Google Play

- В регионах с opt-in (ЕС и другие) собирать данные можно только после согласия. Отозвать его игрок должен иметь возможность в настройках.
- Нужна **ваша** политика конфиденциальности (ссылку Unity использовать нельзя) и ссылка на неё в Play Console и в игре.
- В Play Console заполнить форму Data safety. Какие именно пункты отмечать для Unity Analytics, я не проверял: смотрите страницу Unity о приватности.
- Если в аудитории дети младше 13 лет, действуют дополнительные требования (согласие родителей, политика Families).

## Осталось

1. Вписать адрес политики конфиденциальности в `Consent.prefab` → Consent View → Privacy Url. Пока поле пустое, ссылка в окне скрыта.
2. Узнать, использует ли разработчик рекламы Firebase.
