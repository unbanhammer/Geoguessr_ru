(() => {
  "use strict";
  if (window.__ggRuTranslator) return;
  window.__ggRuTranslator = true;

  // Имя из Steam не переводим: это ник игрока, а не текст интерфейса.
  const STEAM_NAME = String(window.__ggRuSteamName || "").trim().toLowerCase();

  // Никнеймы, которые встретились в интерфейсе. Их нельзя переводить.
  const NICKNAMES = new Set();
  if (STEAM_NAME) NICKNAMES.add(STEAM_NAME);

  // Оригинальный текст узлов — чтобы вернуть ник, если он был переведён раньше.
  const ORIGINALS = new WeakMap();

  // ---------------------------------------------------------------------------
  // Настройки
  // ---------------------------------------------------------------------------
  // Неизвестные строки интерфейса отправляются в Google Translate по HTTPS.
  // Никнеймы и известные поля чата исключаются фильтрами ниже.
  const CACHE_KEY = "__ggru_cache_v3";
  const MAX_CACHE = 6000;
  const BATCH_MAX_ITEMS = 40;
  const BATCH_MAX_CHARS = 1000;
  const REQUEST_DELAY = 120;
  const ONLINE_TRANSLATION_ALLOWED = window.__ggRuAllowOnlineTranslation === true;

  // ---------------------------------------------------------------------------
  // Базовый словарь: самые частые термины интерфейса.
  // Он имеет приоритет над машинным переводом.
  // ---------------------------------------------------------------------------
  const SEED = {
    // Общее
    "Play": "Играть",
    "Play now": "Играть",
    "Play again": "Играть снова",
    "Play a game": "Сыграть партию",
    "Continue": "Продолжить",
    "Resume": "Продолжить",
    "Start": "Начать",
    "Start game": "Начать игру",
    "Finish": "Завершить",
    "Exit": "Выход",
    "Quit": "Выйти",
    "Quit game": "Выйти из игры",
    "Back": "Назад",
    "Back to game": "Вернуться в игру",
    "Back to menu": "Вернуться в меню",
    "Back to lobby": "Вернуться в лобби",
    "Return to menu": "Вернуться в меню",
    "Close": "Закрыть",
    "Cancel": "Отмена",
    "Confirm": "Подтвердить",
    "Accept": "Принять",
    "Decline": "Отклонить",
    "OK": "ОК",
    "Yes": "Да",
    "No": "Нет",
    "Next": "Далее",
    "Next round": "Следующий раунд",
    "Skip": "Пропустить",
    "Save": "Сохранить",
    "Apply": "Применить",
    "Reset": "Сбросить",
    "Reset to default": "Сбросить настройки",
    "Delete": "Удалить",
    "Edit": "Редактировать",
    "Create": "Создать",
    "Share": "Поделиться",
    "Copy": "Копировать",
    "Copy link": "Копировать ссылку",
    "Copied": "Скопировано",
    "Search": "Поиск",
    "Filter": "Фильтр",
    "Sort": "Сортировка",
    "All": "Все",
    "Loading": "Загрузка",
    "Loading...": "Загрузка...",
    "Loading map": "Загрузка карты",
    "Retry": "Повторить",
    "Try again": "Попробовать снова",
    "Reload": "Перезагрузить",
    "Refresh": "Обновить",
    "Home": "Главная",
    "Menu": "Меню",
    "Main menu": "Главное меню",
    "Settings": "Настройки",
    "Game settings": "Настройки игры",
    "General": "Общие",
    "Account": "Аккаунт",
    "Profile": "Профиль",
    "Stats": "Статистика",
    "Statistics": "Статистика",
    "Notifications": "Уведомления",
    "Messages": "Сообщения",
    "Chat": "Чат",
    "Send": "Отправить",
    "Send message": "Отправить сообщение",
    "Type a message": "Введите сообщение",
    "Help": "Помощь",
    "Support": "Поддержка",
    "FAQ": "Частые вопросы",
    "News": "Новости",
    "Updates": "Обновления",
    "Privacy": "Конфиденциальность",
    "Terms": "Условия",
    "About": "О проекте",
    "Report": "Пожаловаться",
    "Block": "Заблокировать",
    "Mute": "Без звука",
    "Unmute": "Включить звук",
    "Show": "Показать",
    "Hide": "Скрыть",
    "On": "Вкл.",
    "Off": "Выкл.",
    "Auto": "Авто",
    "Manual": "Вручную",
    "Enabled": "Включено",
    "Disabled": "Отключено",
    "Enable": "Включить",
    "Disable": "Выключить",
    "Default": "По умолчанию",
    "Advanced": "Дополнительно",
    "Basic": "Основное",
    "Language": "Язык",
    "Change language": "Сменить язык",
    "Select language": "Выберите язык",
    "English": "Английский",
    "Russian": "Русский",
    "German": "Немецкий",
    "French": "Французский",
    "Spanish": "Испанский",
    "Italian": "Итальянский",
    "Portuguese": "Португальский",
    "Dutch": "Нидерландский",
    "Swedish": "Шведский",
    "Polish": "Польский",
    "Turkish": "Турецкий",
    "Japanese": "Японский",
    "Korean": "Корейский",
    "Chinese": "Китайский",

    // Звук и видео
    "Sound": "Звук",
    "Audio": "Аудио",
    "Music": "Музыка",
    "Volume": "Громкость",
    "Master volume": "Общая громкость",
    "Sound effects": "Звуковые эффекты",
    "Effects": "Эффекты",
    "Voice": "Голос",
    "Video": "Видео",
    "Display": "Экран",
    "Graphics": "Графика",
    "Quality": "Качество",
    "Low": "Низкое",
    "Medium": "Среднее",
    "High": "Высокое",
    "Ultra": "Ультра",
    "Custom": "Пользовательское",
    "Resolution": "Разрешение",
    "Fullscreen": "Полный экран",
    "Windowed": "В окне",
    "Borderless": "Без рамок",
    "Window mode": "Режим окна",
    "VSync": "Вертикальная синхронизация",
    "FPS": "FPS",
    "Show FPS": "Показывать FPS",
    "Controls": "Управление",
    "Gameplay": "Игровой процесс",

    // Аккаунт и вход
    "Log in": "Войти",
    "Sign in": "Войти",
    "Log out": "Выйти",
    "Sign out": "Выйти",
    "Sign up": "Зарегистрироваться",
    "Create account": "Создать аккаунт",
    "Username": "Имя пользователя",
    "Password": "Пароль",
    "Email": "Электронная почта",
    "Forgot password?": "Забыли пароль?",
    "Continue with Steam": "Продолжить через Steam",
    "Continue with Google": "Продолжить через Google",
    "Continue with Apple": "Продолжить через Apple",
    "Continue with Facebook": "Продолжить через Facebook",

    // Игровые режимы и разделы
    "Singleplayer": "Одиночная игра",
    "Multiplayer": "Мультиплеер",
    "Competitive": "Соревновательный",
    "Duels": "Дуэли",
    "Ranked Duels": "Рейтинговые дуэли",
    "Unranked Duels": "Дуэли без рейтинга",
    "Battle Royale": "Королевская битва",
    "Daily Challenge": "Ежедневное испытание",
    "Daily Quiz": "Ежедневная викторина",
    "Challenge": "Испытание",
    "Quickplay": "Быстрая игра",
    "Quick Play": "Быстрая игра",
    "Party": "Группа",
    "Lobby": "Лобби",
    "Maps": "Карты",
    "Map": "Карта",
    "Mapmaker": "Редактор карт",
    "Map Maker": "Редактор карт",
    "Community Maps": "Карты сообщества",
    "My Maps": "Мои карты",
    "Favorites": "Избранное",
    "Recently Played": "Недавно сыгранные",
    "Trending": "Популярное",
    "Most Played": "Самые популярные",
    "New Maps": "Новые карты",
    "Create Map": "Создать карту",
    "Create a map": "Создать карту",
    "Search for a map": "Поиск карты",
    "Explore": "Исследовать",
    "Explorer Mode": "Режим исследователя",
    "Career": "Карьера",
    "Campaign": "Кампания",
    "Leagues": "Лиги",
    "Tournaments": "Турниры",
    "Cups": "Кубки",
    "Shop": "Магазин",
    "Store": "Магазин",
    "Battle Pass": "Боевой пропуск",
    "Season": "Сезон",
    "Rewards": "Награды",
    "Reward": "Награда",
    "Claim": "Получить",
    "Claimed": "Получено",
    "Premium": "Премиум",
    "Free": "Бесплатно",
    "Pro": "Pro",
    "Buy": "Купить",
    "Subscribe": "Подписаться",
    "Manage": "Управлять",
    "Get started": "С чего начать",
    "Getting started": "С чего начать",
    "Claim offer": "Получить предложение",
    "Claim offer!": "Получить предложение!",
    "View offer": "Посмотреть предложение",
    "Get discount": "Получить скидку",
    "Claim reward": "Получить награду",
    "Claim rewards!": "Получить награды!",
    "Claim 48h mission reward": "Получить награду за 48-часовую миссию",
    "Start your streak": "Начните серию",
    "Play 1 game in the mobile app": "Сыграйте 1 игру в мобильном приложении",
    "Play your first Quickplay game": "Сыграйте свою первую игру в Quickplay",
    "Get a closer guess than your opponent": "Сделайте более точное предположение, чем соперник",
    "Guess the correct country": "Угадайте правильную страну",
    "Guess the correct country in Quickplay": "Угадайте правильную страну в Quickplay",
    "Complete your first Daily Challenge": "Пройдите своё первое ежедневное испытание",
    "Recent opponents": "Недавние соперники",
    "Recent opponent from Duels": "Недавний соперник из Дуэлей",

    // Акции и события
    "New yearly subscriptions": "Годовые подписки",
    "NEW YEARLY SUBSCRIPTIONS": "ГОДОВЫЕ ПОДПИСКИ",
    "New yearly subscription": "Годовая подписка",
    "Yearly subscriptions": "Годовые подписки",
    "Yearly subscription": "Годовая подписка",
    "Get deal": "Получить скидку",
    "Get the deal": "Получить скидку",
    "Get this deal": "Получить скидку",
    "Free the hammer": "Освободите молоток",
    "Free the Hammer": "Освободите молоток",
    "FREE THE HAMMER": "ОСВОБОДИТЕ МОЛОТОК",

    // Магазин и редактор аватара
    "Hair": "Причёска",
    "Lower body": "Низ",
    "Items": "Предметы",
    "Item": "Предмет",
    "Coins": "Монеты",
    "Top up": "Пополнить",
    "Avatar Builder": "Редактор аватара",
    "Visit avatar builder": "Открыть редактор аватара",
    "Your items will soon show up in your Avatar Builder!": "Ваши предметы скоро появятся в редакторе аватара!",
    "Remixable palettes": "Палитры для ремикса",
    "Daily showcases": "Ежедневные витрины",
    "Daily exclusives": "Ежедневные эксклюзивы",
    "Daily items": "Ежедневные предметы",
    "Featured items": "Рекомендуемые предметы",
    "Daily coins": "Ежедневные монеты",
    "Your coins": "Ваши монеты",
    "Get coins": "Получить монеты",
    "Buy coins": "Купить монеты",
    "Daily Mission": "Ежедневная миссия",
    "Daily mission": "Ежедневная миссия",
    "Available to all items": "Доступно для всех предметов",
    "Access all items": "Доступ ко всем предметам",
    "Elite": "Elite",
    "Become Elite": "Стать Elite",
    "Go elite": "Стать Elite",
    "Elite only": "Только для Elite",
    "Requires Elite": "Требуется Elite",
    "Elite exclusive": "Эксклюзив Elite",
    "Exclusive enhancements can turn all your items into golden versions.": "Эксклюзивные улучшения превращают все ваши предметы в золотые версии.",
    "Level": "Уровень",
    "XP": "XP",
    "Progress": "Прогресс",
    "Rank": "Ранг",
    "Rating": "Рейтинг",
    "ELO": "ELO",
    "MMR": "MMR",
    "Tier": "Лига",
    "Bronze": "Бронза",
    "Silver": "Серебро",
    "Gold": "Золото",
    "Platinum": "Платина",
    "Diamond": "Алмаз",
    "Master": "Мастер",
    "Grandmaster": "Гроссмейстер",
    "Champion": "Чемпион",
    "Unranked": "Без рейтинга",
    "Placement": "Отборочные",
    "Placements": "Отборочные матчи",
    "Promotion": "Повышение",
    "Demotion": "Понижение",
    "Leaderboard": "Таблица лидеров",
    "Leaderboards": "Таблицы лидеров",
    "Top Players": "Лучшие игроки",
    "Global": "Глобальный",
    "Friends": "Друзья",
    "Weekly": "Недельные",
    "Monthly": "Месячные",
    "All Time": "За всё время",
    "Win Rate": "Процент побед",
    "Games Played": "Сыграно игр",
    "Average Score": "Средний счёт",
    "Best Score": "Лучший счёт",
    "Total Score": "Общий счёт",
    "Accuracy": "Точность",
    "Average Distance": "Среднее расстояние",
    "Best Distance": "Лучшее расстояние",
    "Current Streak": "Текущая серия",
    "Longest Streak": "Лучшая серия",
    "Streak": "Серия",
    "Wins": "Победы",
    "Losses": "Поражения",
    "Draws": "Ничьи",
    "Games": "Игры",
    "Points": "Очки",
    "Score": "Счёт",

    // Матч и дуэли
    "Find a match": "Найти матч",
    "Find Match": "Найти матч",
    "Matchmaking": "Поиск матча",
    "Searching for opponent": "Поиск соперника",
    "Searching for an opponent": "Поиск соперника",
    "Cancel search": "Отменить поиск",
    "Opponent found": "Соперник найден",
    "Match found": "Матч найден",
    "Waiting for opponent": "Ожидание соперника",
    "Waiting for players": "Ожидание игроков",
    "Waiting for host": "Ожидание организатора",
    "Opponent is guessing": "Соперник делает предположение",
    "Opponent disconnected": "Соперник отключился",
    "Opponent left": "Соперник вышел",
    "Your turn": "Ваш ход",
    "Make your guess": "Сделайте предположение",
    "Make a guess": "Сделать предположение",
    "Place your pin": "Поставьте метку",
    "Place your guess": "Поставьте метку",
    "Guess": "Угадать",
    "Guess the location": "Угадайте место",
    "Submit": "Отправить",
    "Submit guess": "Отправить",
    "Confirm guess": "Подтвердить",
    "Round": "Раунд",
    "Rounds": "Раунды",
    "Match": "Матч",
    "Time": "Время",
    "Time left": "Осталось времени",
    "Timer": "Таймер",
    "Distance": "Расстояние",
    "Health": "Здоровье",
    "Damage": "Урон",
    "Damage multiplier": "Множитель урона",
    "Power-ups": "Бонусы",
    "No power-ups": "Без бонусов",
    "Multiplier": "Множитель",
    "Perfect guess": "Идеальное предположение",
    "Bullseye": "В точку",
    "Correct": "Верно",
    "Incorrect": "Неверно",
    "Correct answer": "Правильный ответ",
    "The correct location was": "Правильное место —",
    "Victory": "Победа",
    "Defeat": "Поражение",
    "Draw": "Ничья",
    "You won": "Вы победили",
    "You lost": "Вы проиграли",
    "You won the match!": "Вы победили в матче!",
    "You lost the match": "Вы проиграли матч",
    "It's a draw": "Ничья",
    "Rematch": "Реванш",
    "Surrender": "Сдаться",
    "Forfeit": "Сдаться",
    "Leave": "Выйти",
    "Leave party": "Покинуть группу",
    "Leave lobby": "Покинуть лобби",
    "Kick player": "Выгнать игрока",
    "Transfer host": "Передать роль организатора",
    "Host": "Организатор",
    "Ready": "Готов",
    "Not ready": "Не готов",
    "Ready up": "Готов",
    "Start in": "Начало через",
    "Starting in": "Начало через",
    "Game starting": "Игра начинается",
    "Round over": "Раунд окончен",
    "Final round": "Последний раунд",
    "Sudden death": "Внезапная смерть",
    "Tiebreaker": "Тай-брейк",
    "Overtime": "Овертайм",
    "Final results": "Итоговые результаты",
    "Results": "Результаты",
    "Summary": "Итоги",
    "Total": "Всего",
    "Average": "В среднем",
    "Best": "Лучший",
    "New": "Новый",
    "Invite": "Пригласить",
    "Invite a friend": "Пригласить друга",
    "Invite friends": "Пригласить друзей",
    "Copy invite link": "Копировать ссылку-приглашение",
    "Invite link": "Ссылка-приглашение",
    "Party code": "Код группы",
    "Join code": "Код подключения",
    "Enter code": "Введите код",
    "Join": "Присоединиться",
    "Join party": "Присоединиться к группе",
    "Join lobby": "Присоединиться к лобби",
    "Players": "Игроки",
    "Player": "Игрок",
    "Spectate": "Наблюдать",
    "Spectators": "Зрители",
    "Watch": "Смотреть",
    "Live": "В эфире",
    "Replay": "Повтор",
    "Add friend": "Добавить друга",
    "Remove friend": "Удалить друга",
    "Friends online": "Друзья онлайн",
    "Online": "В сети",
    "Offline": "Не в сети",
    "In game": "В игре",
    "Away": "Отошёл",
    "Connected": "Подключено",
    "Disconnected": "Отключено",
    "Connection lost": "Соединение потеряно",
    "Reconnecting": "Переподключение",
    "Connection": "Соединение",
    "Server": "Сервер",
    "Region": "Регион",
    "Ping": "Пинг",
    "Latency": "Задержка",
    "Queue": "Очередь",
    "In queue": "В очереди",
    "Queue time": "Время в очереди",
    "Estimated wait": "Ожидаемое время",
    "Map selection": "Выбор карты",
    "Difficulty": "Сложность",
    "Duration": "Длительность",
    "Location": "Место",
    "Country": "Страна",
    "City": "Город",
    "Street": "Улица",
    "Landmark": "Достопримечательность",
    "World": "Мир",
    "Europe": "Европа",
    "Asia": "Азия",
    "Africa": "Африка",
    "North America": "Северная Америка",
    "South America": "Южная Америка",
    "Oceania": "Океания",
    "Antarctica": "Антарктида",
    "All countries": "Все страны",
    "Country Streak": "Серия стран",
    "US State Streak": "Серия штатов США",
    "City Streak": "Серия городов",

    // Ошибки и подтверждения
    "Are you sure?": "Вы уверены?",
    "Are you sure you want to leave?": "Вы уверены, что хотите выйти?",
    "Your progress will be lost": "Ваш прогресс будет потерян",
    "Map not found": "Карта не найдена",
    "Invalid code": "Неверный код",
    "Something went wrong": "Что-то пошло не так",
    "Error": "Ошибка",
    "Warning": "Предупреждение",
    "Success": "Готово",
    "Congratulations": "Поздравляем",
    "Game over": "Игра окончена",
    "Time's up": "Время вышло",
    "Paused": "Пауза",
    "Pause": "Пауза"
  };

  // ---------------------------------------------------------------------------
  // Кэш
  // ---------------------------------------------------------------------------
  let cache = Object.create(null);
  try {
    const stored = JSON.parse(localStorage.getItem(CACHE_KEY) || "{}");
    if (stored && typeof stored === "object" && !Array.isArray(stored)) {
      const keys = Object.keys(stored).slice(-MAX_CACHE);
      for (const key of keys) {
        const value = stored[key];
        if (key.length <= 500 && typeof value === "string" && value.length <= 500)
          cache[key] = value;
      }
    }
  } catch (e) {}
  for (const key in SEED) {
    cache[key] = SEED[key];
  }

  const pending = new Map();
  let queue = [];
  let timer = null;
  let inFlight = false;
  let failures = 0;

  const SKIP_TAGS = new Set([
    "SCRIPT", "STYLE", "NOSCRIPT", "TEXTAREA", "CODE", "PRE",
    "SVG", "CANVAS", "INPUT", "VIDEO", "AUDIO"
  ]);
  const CYR = /[А-Яа-яЁё]/;
  const LAT = /[A-Za-z]/;

  // Элементы, в которых живут никнеймы. Их не переводим ни при каких условиях.
  const NAME_SELECTOR = [
    "a[href*='/user/']", "a[href*='/player/']", "a[href*='/profile/']",
    "[class*='username' i]", "[class*='user-name' i]", "[class*='userName' i]",
    "[class*='nick' i]", "[class*='player-name' i]", "[class*='playerName' i]",
    "[class*='display-name' i]", "[class*='displayName' i]",
    "[class*='headerRight' i]", "[class*='usernameWrapper' i]", "[class*='avatarNick' i]",
    "[data-testid*='username' i]", "[data-testid*='nickname' i]",
    "[data-testid*='player-name' i]", "[data-testid*='user-name' i]"
  ].join(",");

  function addNickname(raw) {
    const name = String(raw || "").replace(/\s+/g, " ").trim();
    if (name.length < 2 || name.length > 48) return;
    NICKNAMES.add(name.toLowerCase());
  }

  function isNickname(text) {
    const t = String(text || "").replace(/\s+/g, " ").trim().toLowerCase();
    if (!t) return false;
    if (NICKNAMES.has(t)) return true;
    if (STEAM_NAME.length >= 3 && t.indexOf(STEAM_NAME) !== -1) return true;
    for (const name of NICKNAMES) {
      if (name.length < 4) continue;
      if (t === name || t.indexOf(" " + name + " ") !== -1 ||
          t.indexOf(name + " ") === 0 || t.endsWith(" " + name)) return true;
    }
    return false;
  }

  // Регистрирует текст элемента как ник и возвращает оригинальные значения,
  // если переводчик успел заменить их до того, как элемент был распознан.
  function registerNameElement(el) {
    if (!el || !el.ownerDocument) return;
    const walker = el.ownerDocument.createTreeWalker(el, NodeFilter.SHOW_TEXT, null);
    let n;
    while ((n = walker.nextNode())) {
      const original = ORIGINALS.get(n);
      const value = (original !== undefined ? original : n.nodeValue || "").replace(/\s+/g, " ").trim();
      if (value) addNickname(value);
      if (original !== undefined) {
        n.nodeValue = original;
        ORIGINALS.delete(n);
      }
    }
  }

  function collectNicknames(root) {
    if (!root || root.nodeType !== 1) return;
    try {
      if (root.matches && root.matches(NAME_SELECTOR)) registerNameElement(root);
      const nodes = root.querySelectorAll ? root.querySelectorAll(NAME_SELECTOR) : [];
      for (const el of nodes) registerNameElement(el);
      const imgs = root.querySelectorAll ? root.querySelectorAll("img[alt]") : [];
      for (const img of imgs) {
        const alt = (img.getAttribute("alt") || "").replace(/\s+/g, " ").trim();
        if (alt.length >= 2 && alt.length <= 48 &&
            !/^(avatar|logo|icon|image|flag|country|map|user|profile|steam|geoguessr)$/i.test(alt)) {
          addNickname(alt);
        }
      }
    } catch (e) {}
  }

  function isSkippable(el) {
    if (!el || !el.tagName) return true;
    if (SKIP_TAGS.has(el.tagName)) return true;
    if (el.ownerSVGElement) return true;
    if (el.isContentEditable) return true;
    if (el.closest) {
      if (el.closest(".gm-style, .gm-style-cc, [data-ggru-skip], [contenteditable='true']")) return true;
      if (el.closest("a[href*='/user/'], a[href*='/player/'], a[href*='/profile/']")) return true;
      if (el.closest("[data-testid*='chat'], [class*='chat-message'], [class*='chatMessage']")) return true;
      if (el.closest(NAME_SELECTOR)) return true;
    }
    const cls = typeof el.className === "string" ? el.className : "";
    if (/(username|player-name|nickname|avatar|profile-name|user-name|display-name)/i.test(cls)) return true;
    const tid = (el.getAttribute && (el.getAttribute("data-testid") || "")) || "";
    if (/(username|player-name|nickname|avatar|display-name)/i.test(tid)) return true;
    return false;
  }

  function shouldTranslate(raw) {
    if (!raw) return false;
    const t = raw.trim();
    if (t.length < 2 || t.length > 500) return false;
    if (isNickname(t)) return false;
    if (CYR.test(t)) return false;
    if (!LAT.test(t)) return false;
    const letters = (t.match(/[A-Za-z]/g) || []).length;
    if (letters / t.length < 0.28) return false;
    if (/^(https?:\/\/|www\.|mailto:|file:)/i.test(t)) return false;
    if (/^[\w.+-]+@[\w.-]+\.\w+$/.test(t)) return false;
    if (/^[\d\s.,:;!?%+\-–—/()#&@'"«»…]+$/.test(t)) return false;
    if (/^[A-Z0-9_]{2,6}$/.test(t) && !/[AEIOUY]/i.test(t)) return false;
    return true;
  }

  function lookup(text) {
    if (Object.prototype.hasOwnProperty.call(cache, text)) return cache[text];
    const lower = text.toLowerCase();
    if (Object.prototype.hasOwnProperty.call(cache, lower)) return cache[lower];
    const cap = text.charAt(0).toUpperCase() + lower.slice(1);
    if (Object.prototype.hasOwnProperty.call(cache, cap)) return cache[cap];
    return null;
  }

  function enqueue(text, apply) {
    const hit = lookup(text);
    if (hit) { apply(hit); return; }
    // Внешний перевод выполняется только после явного согласия в патчере.
    if (!ONLINE_TRANSLATION_ALLOWED) return;
    let set = pending.get(text);
    if (!set) {
      // Не накапливаем бесконечную очередь на медленных или изменившихся страницах.
      if (queue.length >= 800) return;
      set = new Set();
      pending.set(text, set);
      queue.push(text);
    }
    set.add(apply);
    if (!timer && !inFlight) timer = setTimeout(flush, REQUEST_DELAY);
  }

  function pickBatch() {
    const batch = [];
    let chars = 0;
    while (queue.length && batch.length < BATCH_MAX_ITEMS) {
      const next = queue[0];
      if (batch.length && chars + next.length > BATCH_MAX_CHARS) break;
      queue.shift();
      batch.push(next);
      chars += next.length;
    }
    return batch;
  }

  async function flush() {
    timer = null;
    if (inFlight) return;
    const batch = pickBatch();
    if (!batch.length) return;
    inFlight = true;
    const url = "https://translate.googleapis.com/translate_a/t?client=gtx&sl=en&tl=ru&format=text&q=" +
      batch.map(encodeURIComponent).join("&q=");
    const controller = new AbortController();
    const requestTimeout = setTimeout(() => controller.abort(), 10000);
    try {
      const res = await fetch(url, {
        credentials: "omit",
        cache: "no-store",
        signal: controller.signal
      });
      if (!res.ok) throw new Error("HTTP " + res.status);
      const data = await res.json();
      const arr = Array.isArray(data) ? data : [data];
      for (let i = 0; i < batch.length; i++) {
        let out = arr[i];
        if (Array.isArray(out)) out = out[0];
        const set = pending.get(batch[i]);
        if (typeof out !== "string" || !out.trim()) {
          pending.delete(batch[i]);
          continue;
        }
        cache[batch[i]] = out;
        if (set) {
          pending.delete(batch[i]);
          set.forEach((fn) => {
            try { fn(out); } catch (e) {}
          });
        }
      }
      failures = 0;
    } catch (e) {
      failures++;
      if (failures <= 3) {
        queue = batch.concat(queue);
        await new Promise((r) => setTimeout(r, Math.min(10000, 1500 * failures)));
      } else {
        // Не отправляем запросы бесконечно при блокировке сервиса или отсутствии сети.
        for (const text of batch) pending.delete(text);
        failures = 0;
      }
    } finally {
      clearTimeout(requestTimeout);
      inFlight = false;
      if (queue.length && !timer) timer = setTimeout(flush, failures ? 2000 : REQUEST_DELAY);
      saveCache();
    }
  }

  let saveTimer = null;
  function saveCache() {
    if (saveTimer) return;
    saveTimer = setTimeout(() => {
      saveTimer = null;
      try {
        const keys = Object.keys(cache);
        if (keys.length > MAX_CACHE) {
          for (const k of keys.slice(0, keys.length - MAX_CACHE)) delete cache[k];
        }
        localStorage.setItem(CACHE_KEY, JSON.stringify(cache));
      } catch (e) {}
    }, 3000);
  }

  function translateTextNode(node) {
    if (!node || node.nodeType !== 3) return;
    const parent = node.parentElement;
    if (!parent || isSkippable(parent)) return;
    const raw = node.nodeValue;
    if (!raw || !shouldTranslate(raw)) return;
    const lead = raw.match(/^\s*/)[0];
    const trail = raw.match(/\s*$/)[0];
    const core = raw.slice(lead.length, raw.length - trail.length);
    if (!core) return;
    ORIGINALS.set(node, raw);
    enqueue(core, (ru) => {
      // Ignore stale responses if React/the game changed this node meanwhile.
      if (node.nodeValue !== raw) {
        ORIGINALS.delete(node);
        return;
      }
      const next = lead + ru + trail;
      if (node.nodeValue !== next) node.nodeValue = next;
      ORIGINALS.delete(node);
    });
  }

  function translateAttrs(el) {
    if (!el || !el.getAttribute || isSkippable(el)) return;
    const attrs = ["placeholder", "title", "aria-label", "alt"];
    for (const attr of attrs) {
      const raw = el.getAttribute(attr);
      if (!raw || !shouldTranslate(raw)) continue;
      // alt у аватарок — это ник игрока, его нельзя переводить.
      if (attr === "alt" && el.tagName === "IMG") {
        const src = String(el.currentSrc || el.src || "").toLowerCase();
        if (/(avatar|steam|profile|user|player)/.test(src)) continue;
      }
      const original = raw;
      enqueue(raw.trim(), (ru) => {
        if (el.getAttribute(attr) === original && original !== ru)
          el.setAttribute(attr, ru);
      });
    }
  }

  function walk(root) {
    if (!root) return;
    if (root.nodeType === 3) { translateTextNode(root); return; }
    if (root.nodeType !== 1) return;
    collectNicknames(root);
    if (isSkippable(root)) return;
    translateAttrs(root);
    const walker = document.createTreeWalker(root, NodeFilter.SHOW_TEXT, null);
    let n;
    while ((n = walker.nextNode())) translateTextNode(n);
    if (root.querySelectorAll) {
      const attrs = root.querySelectorAll("[placeholder],[title],[aria-label],[alt]");
      for (const el of attrs) translateAttrs(el);
    }
  }

  const observer = new MutationObserver((muts) => {
    for (const m of muts) {
      if (m.type === "characterData") {
        translateTextNode(m.target);
      } else if (m.type === "childList") {
        for (const n of m.addedNodes) walk(n);
      } else if (m.type === "attributes") {
        translateAttrs(m.target);
      }
    }
  });

  function start() {
    if (!document.body) { setTimeout(start, 250); return; }
    try { document.documentElement.lang = "ru"; } catch (e) {}
    walk(document.body);
    observer.observe(document.body, {
      subtree: true,
      childList: true,
      characterData: true,
      attributes: true,
      attributeFilter: ["placeholder", "title", "aria-label", "alt"]
    });
    setInterval(() => {
      try { walk(document.body); } catch (e) {}
    }, 10000);
  }

  if (document.readyState === "loading") {
    document.addEventListener("DOMContentLoaded", start, { once: true });
  } else {
    start();
  }
})();
