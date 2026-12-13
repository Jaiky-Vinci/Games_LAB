using System;
using System.Collections.Generic;

namespace FindCucumber.Core
{
    public enum GameLanguage
    {
        Ru,
        En
    }

    public static class LocalizationService
    {
        public static GameLanguage CurrentLanguage { get; private set; } = GameLanguage.Ru;
        public static event Action OnLanguageChanged;

        private static readonly Dictionary<string, (string ru, string en)> Table =
            new Dictionary<string, (string ru, string en)>
            {
                // Menu
                { "game_title", ("Find Cucumber", "Find Cucumber") },
                { "game_subtitle", ("Уютный поиск предметов", "Cozy Hidden Object Puzzle") },
                { "in_development", ("4. В разработке", "4. In Development") },
                { "coming_soon_sub", ("Скоро!", "Coming soon!") },
                { "locked_short", ("Закрыто", "Locked") },
                { "unlock_popup_title", ("Уровень закрыт", "Level Locked") },
                { "unlock_popup_desc", ("Найди Огурец на предыдущем уровне или открой этот уровень сразу за {0} монет!", "Find the Cucumber in the previous level, or unlock this level now for {0} coins!") },
                { "unlock_buy_btn", ("Открыть за {0}", "Unlock for {0}") },
                { "not_enough_coins", ("Недостаточно монет! Нужно {0}.", "Not enough coins! Need {0}.") },
                { "level_unlocked_toast", ("Уровень разблокирован!", "Level unlocked!") },
                { "settings", ("Настройки", "Settings") },
                { "cancel", ("Отмена", "Cancel") },

                // Gameplay HUD & Popups
                { "choose_next_title", ("Отлично! Все предметы найдены!", "Great! Category Complete!") },
                { "choose_next_sub", ("Выбери следующий предмет для поиска:", "Choose the next item to search for:") },
                { "cucumber_unlocked_toast", ("Огурец найден! Следующий уровень разблокирован!", "Cucumber found! Next level unlocked!") },
                { "cucumber_found_final_toast", ("Огурец найден! Новые уровни уже в разработке!", "Cucumber found! New levels are in development!") },
                { "category_done_toast", ("Найдены все: {0}!", "All found: {0}!") },
                { "hint_cooldown_toast", ("Подсказка откроется через {0} сек.", "Hint available in {0} sec.") },
                { "hint_used_toast", ("Ищи в подсвеченной области!", "Look inside the glowing area!") },
                { "spam_dizzy_toast", ("Не спеши — присмотрись внимательнее!", "Slow down — take a closer look!") },
                { "slot_done", ("Готово", "Done") },
                { "found_counter", ("{0}/{1}", "{0}/{1}") },

                // Extra Hint Popup (after 3 free hints used on level)
                { "extra_hint_title", ("Подсказки на уровне закончились", "Free Hints Used") },
                { "extra_hint_sub", ("На уровне доступно 3 бесплатные подсказки.\nПолучи дополнительную подсказку:", "You used all 3 free hints on this level.\nGet an extra hint:") },
                { "extra_hint_buy", ("Купить за {0} монет", "Buy for {0} coins") },
                { "extra_hint_ad", ("Смотреть рекламу", "Watch Ad") },
                { "ad_not_available", ("Реклама пока не подключена", "Ads are not connected yet") },

                // Settings
                { "music", ("Музыка", "Music") },
                { "sounds", ("Звуки", "Sound Effects") },
                { "language", ("Язык", "Language") },
                { "on", ("ВКЛ", "ON") },
                { "off", ("ВЫКЛ", "OFF") },
                { "resume", ("Продолжить", "Resume") },
                { "restart_level", ("Начать уровень заново", "Restart Level") },
                { "back_to_menu", ("В главное меню", "Main Menu") },
                { "close", ("Закрыть", "Close") },

                // Victory (no stars — message + 50 coins + Continue to Main Menu)
                { "victory_title", ("Поздравляем! Вы нашли все предметы", "Congratulations! You found all the items!") },
                { "victory_coins", ("+50 монет", "+50 coins") },
                { "continue", ("Продолжить", "Continue") },

                // Tutorial (Level 1)
                { "tut_tap_item", ("Нажми на предмет из нижней панели, чтобы найти его!", "Tap an item shown on the bottom bar to find it!") },
                { "tut_zoom_pan", ("Приближай сцену (щипком или колёсиком) и двигай улицу!", "Zoom in (pinch or scroll) and drag to explore the street!") },
                { "tut_hint", ("Через 1 минуту откроется лупа справа (3 подсказки на уровень)!", "After 1 minute, the hint magnifying glass unlocks (3 per level)!") },
                { "tut_cucumber", ("Найди Огурец с короной, чтобы открыть следующий уровень досрочно!", "Find the crowned Cucumber to unlock the next level early!") },
                { "tut_got_it", ("Понятно", "Got it") },
                { "tut_skip", ("Пропустить", "Skip") }
            };

        public static void Initialize(string savedLangCode)
        {
            CurrentLanguage = string.Equals(savedLangCode, "en", StringComparison.OrdinalIgnoreCase)
                ? GameLanguage.En
                : GameLanguage.Ru;
        }

        public static void SetLanguage(GameLanguage lang)
        {
            if (CurrentLanguage == lang) return;
            CurrentLanguage = lang;
            SaveService.SetLanguage(lang == GameLanguage.En ? "en" : "ru");
            OnLanguageChanged?.Invoke();
        }

        public static void ToggleLanguage()
        {
            SetLanguage(CurrentLanguage == GameLanguage.Ru ? GameLanguage.En : GameLanguage.Ru);
        }

        public static string Get(string key)
        {
            if (string.IsNullOrEmpty(key)) return string.Empty;
            if (Table.TryGetValue(key, out var pair))
            {
                return CurrentLanguage == GameLanguage.Ru ? pair.ru : pair.en;
            }
            return key;
        }

        public static string GetFormatted(string key, params object[] args)
        {
            string template = Get(key);
            try
            {
                return string.Format(template, args);
            }
            catch
            {
                return template;
            }
        }
    }
}
