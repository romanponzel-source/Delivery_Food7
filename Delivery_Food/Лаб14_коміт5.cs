using System;
using System.Globalization;
using System.Text;

// Наскрізний проєкт: «Доставка їжі».
// Лабораторна 14: коди символів, UTF-8, вхід за логіном і паролем, ролі.
// Тільки масиви фіксованої довжини: без List, LINQ, Array.Sort тощо.
class Program
{
    // ===== Головна сутність: замовлення =====
    //
    const int Capacity = 100;
    static int[] ids = new int[Capacity];
    static string[] titles = new string[Capacity];     // страва (склад замовлення)
    static string[] customers = new string[Capacity];      // прізвище клієнта
    static int[] orderStatus = new int[Capacity];           // код статусу з довідника
    static DateTime[] accepted = new DateTime[Capacity];// дата замовлення
    static int[] costs = new int[Capacity];             // сума, грн
    static int count = 0;
    static int nextId = 1;

    // ===== Друга сутність: довідник статусів замовлення =====
    const int StatusCapacity = 20;
    static int[] statusIds = new int[StatusCapacity];
    static string[] statusNames = new string[StatusCapacity];
    static bool[] statusActive = new bool[StatusCapacity];
    static int statusCount = 0;
    static int nextStatusId = 1;

    // ===== Третя сутність: користувач =====
    const int UserCapacity = 20;
    const string RoleAdmin = "адміністратор";
    const string RoleUser = "користувач";
    static int[] userIds = new int[UserCapacity];
    static string[] logins = new string[UserCapacity];
    static int[] hashes = new int[UserCapacity];        // відбиток пароля, а не сам пароль
    static string[] fullNames = new string[UserCapacity];
    static string[] roles = new string[UserCapacity];
    static bool[] userActive = new bool[UserCapacity];
    static int userCount = 0;
    static int nextUserId = 1;
    static int currentUser = -1;                         // індекс того, хто увійшов; -1 — ніхто

    static readonly string[] MonthNames =
        { "Січ", "Лют", "Бер", "Кві", "Тра", "Чер", "Лип", "Сер", "Вер", "Жов", "Лис", "Гру" };

    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;

        EnsureFirstAdmin();
        while (true)
        {
            Console.WriteLine("\n===== Вхід у застосунок =====");
            Console.WriteLine("1. Увійти");
            Console.WriteLine("2. Зареєструватися");
            Console.WriteLine("0. Вийти з програми");
            string choice = ReadLineSafe("Ваш вибір: ").Trim();
            if (choice == "1")
            {
                int u = Login();
                if (u >= 0)
                {
                    currentUser = u;
                    Console.WriteLine($"Вітаємо, {fullNames[u]}! Роль: {roles[u]}.");
                    RunSession();
                    currentUser = -1;
                }
            }
            else if (choice == "2") Register();
            else if (choice == "0") return;
            else Console.WriteLine("Невідомий пункт меню.");
        }
    }

    static bool IsAdmin()
    {
        return currentUser >= 0 && roles[currentUser] == RoleAdmin;
    }

    // Захист у самому методі: сховати пункт меню замало.
    static bool RequireAdmin()
    {
        if (IsAdmin()) return true;
        Console.WriteLine("Доступ заборонено: дія доступна лише адміністратору.");
        return false;
    }

    static void PrintMenu()
    {
        Console.WriteLine($"\n===== Доставка їжі ({logins[currentUser]}, {roles[currentUser]}) =====");
        if (IsAdmin()) Console.WriteLine("1. Додати замовлення");
        Console.WriteLine("2. Переглянути замовлення");
        Console.WriteLine("3. Пошук за назвою страви");
        if (IsAdmin()) Console.WriteLine("4. Змінити замовлення");
        if (IsAdmin()) Console.WriteLine("5. Видалити замовлення");
        Console.WriteLine("6. Зведена таблиця");
        if (IsAdmin()) Console.WriteLine("7. Довідник статусів");
        Console.WriteLine("8. Пошук по всіх полях");
        Console.WriteLine("9. Дослід із кодами символів");
        Console.WriteLine("h. Відбиток рядка (дослід)");
        Console.WriteLine("p. Змінити пароль");
        if (IsAdmin()) Console.WriteLine("u. Користувачі");
        if (IsAdmin()) Console.WriteLine("t. Тестові дані");
        Console.WriteLine("0. Вийти з облікового запису");
    }

    static void RunSession()
    {
        while (currentUser >= 0)
        {
            PrintMenu();
            string choice = ReadLineSafe("Ваш вибір: ").Trim();
            switch (choice)
            {
                case "1": AddRecord(); break;
                case "2": ShowAll(); break;
                case "3": SearchByTitle(); break;
                case "4": EditRecord(); break;
                case "5": DeleteRecord(); break;
                case "6": PivotMenu(); break;
                case "7": StatusMenu(); break;
                case "8": SearchAnywhere(); break;
                case "9": CharExperiment(); break;
                case "h": HashExperiment(); break;
                case "p": ChangePassword(); break;
                case "u": ShowUsers(); break;
                case "t": FillTestData(); break;
                case "0": return;
                default: Console.WriteLine("Невідомий пункт меню."); break;
            }
        }
    }

    // ---------- введення ----------

    static string ReadLineSafe(string prompt)
    {
        Console.Write(prompt);
        string line = Console.ReadLine();
        if (line == null) Environment.Exit(0);       // кінець введення
        if (Console.IsInputRedirected) Console.WriteLine(line); // для протоколу виконання
        return line;
    }

    static string ReadText(string prompt, int minLength, int maxLength)
    {
        while (true)
        {
            string value = Normalize(ReadLineSafe(prompt));
            if (value.Length < minLength) { Console.WriteLine($"Треба щонайменше {minLength} символи."); continue; }
            if (value.Length > maxLength) { Console.WriteLine($"Не більше {maxLength} символів."); continue; }
            return value;
        }
    }

    // Прізвище або назва: лише літери, пробіли, дефіси й апострофи; щонайменше дві літери.
    static string ReadName(string prompt, int minLength, int maxLength)
    {
        while (true)
        {
            string value = ReadText(prompt, minLength, maxLength);
            if (LooksLikeName(value)) return value;
            Console.WriteLine("Дозволені лише літери, пробіли, дефіси й апострофи (щонайменше дві літери).");
        }
    }

    static int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            if (int.TryParse(ReadLineSafe(prompt).Trim(), out int value) && value >= min && value <= max)
                return value;
            Console.WriteLine($"Введіть ціле число від {min} до {max}.");
        }
    }

    static DateTime ReadDate(string prompt)
    {
        while (true)
        {
            string s = ReadLineSafe(prompt).Trim();
            if (DateTime.TryParseExact(s, "dd.MM.yyyy", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d))
                return d;
            Console.WriteLine("Формат дати: дд.мм.рррр.");
        }
    }

    // ---------- робота з рядками ----------

    // Обрізає краї й стискає подвійні пробіли всередині.
    static string Normalize(string input)
    {
        if (input == null) return "";
        string result = input.Trim();
        while (result.Contains("  "))          // потрібен цикл: за один прохід «а   б» стає «а  б»
        {
            result = result.Replace("  ", " ");
        }
        return result;
    }

    // Перевірка за змістом: літери, пробіл, дефіс, апостроф (звичайний і типографський).
    static bool LooksLikeName(string value)
    {
        int letters = 0;
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            if (char.IsLetter(c)) letters++;
            else if (c != ' ' && c != '-' && c != '\'' && c != '’') return false;
        }
        return letters >= 2;
    }

    // Рівно width символів: задовге обрізає з «…», закоротке доповнює пробілами.
    static string Fit(string value, int width)
    {
        if (value.Length <= width) return value.PadRight(width);
        return value.Substring(0, width - 1) + "…";
    }

    static bool Matches(string value, string query, bool fromStart)
    {
        return fromStart
            ? value.StartsWith(query, StringComparison.OrdinalIgnoreCase)
            : value.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0;
    }

    // ---------- коди символів ----------

    // Таблиця: символ, код (кодова позиція Unicode), байтів у UTF-8; підсумок у символах і байтах.
    static void CharExperiment()
    {
        string text = ReadLineSafe("Рядок для дослідження: ");
        if (text.Length == 0) { Console.WriteLine("Порожній рядок."); return; }

        Console.WriteLine($"{"Символ",-9}{"Код",9}{"Байтів UTF-8",15}");
        int symbols = 0;
        int totalBytes = 0;
        int i = 0;
        while (i < text.Length)
        {
            // емодзі й рідкісні знаки в C# займають дві char (сурогатна пара)
            bool pair = char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]);
            int len = pair ? 2 : 1;
            string symbol = text.Substring(i, len);
            int code = pair ? char.ConvertToUtf32(text[i], text[i + 1]) : (int)text[i];
            int bytes = Encoding.UTF8.GetByteCount(symbol);
            string shown = symbol == " " ? "(пробіл)" : symbol;
            Console.WriteLine($"{shown,-9}{code,9}{bytes,15}");
            symbols++;
            totalBytes += bytes;
            i += len;
        }
        Console.WriteLine($"Разом: символів — {symbols}, байтів UTF-8 — {totalBytes} " +
                          $"(text.Length = {text.Length}, GetByteCount = {Encoding.UTF8.GetByteCount(text)}).");
    }

    // ---------- пароль ----------

    // Навчальний відбиток: не пароль, а число, пораховане з кодів символів.
    static int PasswordHash(string password)
    {
        unchecked
        {
            int hash = 7;
            for (int i = 0; i < password.Length; i++)
            {
                hash = hash * 31 + (int)password[i];
            }
            return hash;
        }
    }

    static void HashExperiment()
    {
        string text = ReadLineSafe("Рядок: ");
        int sum = 0;
        for (int i = 0; i < text.Length; i++) sum += (int)text[i];
        Console.WriteLine($"Відбиток: {PasswordHash(text)}; проста сума кодів: {sum}.");
    }

    // Введення без показу символів. Якщо введення перенаправлено (тести), читаємо рядок.
    static string ReadPassword(string prompt)
    {
        Console.Write(prompt);
        if (Console.IsInputRedirected)
        {
            string line = Console.ReadLine() ?? "";
            Console.WriteLine(new string('*', line.Length));
            return line;
        }
        string password = "";
        while (true)
        {
            ConsoleKeyInfo key = Console.ReadKey(true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return password;
            }
            if (key.Key == ConsoleKey.Backspace)
            {
                if (password.Length > 0)
                {
                    password = password.Substring(0, password.Length - 1);
                    Console.Write("\b \b");
                }
                continue;
            }
            password += key.KeyChar;
            Console.Write("*");
        }
    }

    // ---------- користувачі ----------

    static void EnsureFirstAdmin()
    {
        if (userCount > 0) return;
        userIds[0] = nextUserId;
        logins[0] = "admin";
        hashes[0] = PasswordHash("admin123");
        fullNames[0] = "Адміністратор";
        roles[0] = RoleAdmin;
        userActive[0] = true;
        userCount = 1;
        nextUserId++;
        Console.WriteLine("Створено першого адміністратора: логін admin, пароль admin123 (змініть його після входу).");
    }

    static bool Register()
    {
        if (userCount == UserCapacity)
        {
            Console.WriteLine("Більше користувачів додати не можна.");
            return false;
        }
        string login = ReadText("Логін: ", 3, 20);
        if (login.Contains(" "))
        {
            Console.WriteLine("Логін не може містити пробілів.");
            return false;
        }
        for (int i = 0; i < userCount; i++)
        {
            if (logins[i].ToLower() == login.ToLower())
            {
                Console.WriteLine("Такий логін уже зайнятий.");
                return false;
            }
        }
        string password = ReadPassword("Пароль: ");
        if (password.Length < 4)
        {
            Console.WriteLine("Пароль закороткий.");
            return false;
        }
        userIds[userCount] = nextUserId;
        logins[userCount] = login;
        hashes[userCount] = PasswordHash(password);
        fullNames[userCount] = ReadName("Прізвище та ім'я: ", 2, 40);
        roles[userCount] = RoleUser;                 // роль завжди «користувач»
        userActive[userCount] = true;
        userCount++;
        nextUserId++;
        Console.WriteLine($"Користувача {login} створено.");
        return true;
    }

    // Повертає індекс користувача або -1. Одне повідомлення на всі причини відмови.
    static int Login()
    {
        string login = ReadText("Логін: ", 1, 20);
        string password = ReadPassword("Пароль: ");
        int hash = PasswordHash(password);
        for (int i = 0; i < userCount; i++)
        {
            if (logins[i].ToLower() == login.ToLower() && hashes[i] == hash && userActive[i])
                return i;
        }
        Console.WriteLine("Неправильний логін або пароль.");
        return -1;
    }

    static void ChangePassword()
    {
        if (currentUser < 0) return;
        string old = ReadPassword("Поточний пароль: ");
        if (PasswordHash(old) != hashes[currentUser])
        {
            Console.WriteLine("Поточний пароль неправильний.");
            return;
        }
        string first = ReadPassword("Новий пароль: ");
        if (first.Length < 4)
        {
            Console.WriteLine("Пароль закороткий.");
            return;
        }
        string second = ReadPassword("Повторіть новий пароль: ");
        if (first != second)
        {
            Console.WriteLine("Паролі не збігаються, пароль не змінено.");
            return;
        }
        hashes[currentUser] = PasswordHash(first);
        Console.WriteLine("Пароль змінено.");
    }

    static void ShowUsers()
    {
        if (!RequireAdmin()) return;
        Console.WriteLine($"{"Код",4} {"Логін",-12} {"Відбиток",12} {"Ім'я",-20} {"Роль",-14}");
        for (int i = 0; i < userCount; i++)
            Console.WriteLine($"{userIds[i],4} {Fit(logins[i], 12)} {hashes[i],12} {Fit(fullNames[i], 20)} {roles[i],-14}");
    }

    // ---------- довідник ----------

    static int StatusIndex(int id)
    {
        for (int i = 0; i < statusCount; i++)
            if (statusIds[i] == id) return i;
        return -1;
    }

    static string StatusName(int id)
    {
        int i = StatusIndex(id);
        return i >= 0 ? statusNames[i] : "(невідома)";
    }

    static int ActiveStatusCount()
    {
        int n = 0;
        for (int i = 0; i < statusCount; i++)
            if (statusActive[i]) n++;
        return n;
    }

    // Додає статус; false, якщо довідник заповнений або назва вже є.
    static bool AddStatusCore(string name)
    {
        if (statusCount == StatusCapacity) return false;
        for (int i = 0; i < statusCount; i++)
            if (statusNames[i].ToLower() == name.ToLower()) return false;
        statusIds[statusCount] = nextStatusId;
        statusNames[statusCount] = name;
        statusActive[statusCount] = true;
        statusCount++;
        nextStatusId++;
        return true;
    }

    static void AddStatus()
    {
        if (statusCount == StatusCapacity)
        {
            Console.WriteLine("Довідник заповнений.");
            return;
        }
        string name = ReadName("Назва статусу: ", 2, 20);
        if (AddStatusCore(name))
            Console.WriteLine($"Статус «{name}» додано.");
        else
            Console.WriteLine("Такий статус уже є.");
    }

    static void ShowStatuses()
    {
        if (statusCount == 0)
        {
            Console.WriteLine("Довідник порожній.");
            return;
        }
        Console.WriteLine($"{"Код",4} {"Назва",-20} {"Стан",-10}");
        for (int i = 0; i < statusCount; i++)
            Console.WriteLine($"{statusIds[i],4} {statusNames[i],-20} {(statusActive[i] ? "активна" : "вимкнена"),-10}");
    }

    static void SetStatusActive(bool active)
    {
        if (statusCount == 0) { Console.WriteLine("Довідник порожній."); return; }
        ShowStatuses();
        int id = ReadInt("Код статусу: ", 1, int.MaxValue);
        int idx = StatusIndex(id);
        if (idx < 0) { Console.WriteLine("Такого коду немає."); return; }
        if (statusActive[idx] == active)
        {
            Console.WriteLine(active ? "Він уже активний." : "Він уже вимкнений.");
            return;
        }
        statusActive[idx] = active;
        Console.WriteLine(active ? "Статус увімкнено." : "Статус вимкнено (старі замовлення зберігають назву).");
    }

    static void StatusMenu()
    {
        if (!RequireAdmin()) return;
        while (true)
        {
            Console.WriteLine("\n--- Довідник статусів ---");
            Console.WriteLine("1. Додати\n2. Переглянути\n3. Вимкнути\n4. Увімкнути\n0. Назад");
            string c = ReadLineSafe("Ваш вибір: ").Trim();
            if (c == "1") AddStatus();
            else if (c == "2") ShowStatuses();
            else if (c == "3") SetStatusActive(false);
            else if (c == "4") SetStatusActive(true);
            else if (c == "0") return;
            else Console.WriteLine("Невідомий пункт меню.");
        }
    }

    // Показує активні статуси та просить вибрати код.
    static int ChooseStatus()
    {
        Console.WriteLine("Доступні статуси:");
        for (int i = 0; i < statusCount; i++)
            if (statusActive[i]) Console.WriteLine($"  {statusIds[i]}. {statusNames[i]}");
        while (true)
        {
            int id = ReadInt("Код статусу: ", 1, int.MaxValue);
            int idx = StatusIndex(id);
            if (idx >= 0 && statusActive[idx]) return id;
            Console.WriteLine("Такого активного статусу немає.");
        }
    }

    // ---------- записи ----------

    static int FindIndexById(int id)
    {
        for (int i = 0; i < count; i++)
            if (ids[i] == id) return i;
        return -1;
    }

    static void AddRecordCore(string title, string customer, int statusId, DateTime date, int cost)
    {
        ids[count] = nextId;
        titles[count] = title;
        customers[count] = customer;
        orderStatus[count] = statusId;
        accepted[count] = date;
        costs[count] = cost;
        count++;
        nextId++;
    }

    static void AddRecord()
    {
        if (!RequireAdmin()) return;
        if (count == Capacity) { Console.WriteLine("Сховище заповнене."); return; }
        if (ActiveStatusCount() == 0)
        {
            Console.WriteLine("Немає активних статусів. Спершу додайте їх у довіднику (пункт 7).");
            return;
        }
        string title = ReadText("Страва: ", 2, 60);
        string customer = ReadName("Прізвище клієнта: ", 2, 30);
        int statusId = ChooseStatus();
        DateTime date = ReadDate("Дата замовлення (дд.мм.рррр): ");
        int cost = ReadInt("Сума, грн: ", 0, 1000000);
        AddRecordCore(title, customer, statusId, date, cost);
        Console.WriteLine($"Замовлення №{nextId - 1} додано.");
    }

    static void PrintHeader()
    {
        Console.WriteLine($"{"Код",4} {"Страва",-26} {"Клієнт",-14} {"Статус",-20} {"Дата",-10} {"Грн",8}");
    }

    static void PrintRow(int i, string note = "")
    {
        Console.WriteLine($"{ids[i],4} {Fit(titles[i], 26)} {Fit(customers[i], 14)} " +
                          $"{Fit(StatusName(orderStatus[i]), 20)} {accepted[i]:dd.MM.yyyy} {costs[i],8}{note}");
    }

    static void ShowAll()
    {
        if (count == 0) { Console.WriteLine("Замовлень поки немає."); return; }
        PrintHeader();
        for (int i = 0; i < count; i++) PrintRow(i);
        Console.WriteLine($"Усього замовлень: {count}.");
    }

    static void SearchByTitle()
    {
        string query = Normalize(ReadLineSafe("Частина назви страви: "));
        if (query.Length == 0) { Console.WriteLine("Нічого шукати."); return; }
        int found = 0;
        for (int i = 0; i < count; i++)
        {
            if (titles[i].IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (found == 0) PrintHeader();
                PrintRow(i);
                found++;
            }
        }
        Console.WriteLine(found == 0 ? $"За запитом «{query}» нічого не знайдено." : $"Знайдено записів: {found}.");
    }

    // Рівень Б: один запит у всіх текстових полях, із зазначенням поля збігу.
    static void SearchAnywhere()
    {
        string query = Normalize(ReadLineSafe("Запит: "));
        if (query.Length == 0) { Console.WriteLine("Нічого шукати."); return; }
        Console.WriteLine("1. Будь-де у значенні\n2. Тільки з початку значення");
        bool fromStart = ReadInt("Режим: ", 1, 2) == 2;
        int found = 0;
        for (int i = 0; i < count; i++)
        {
            string where = "";
            if (Matches(titles[i], query, fromStart)) where = "страва";
            if (Matches(customers[i], query, fromStart)) where += (where.Length > 0 ? ", " : "") + "клієнт";
            if (Matches(StatusName(orderStatus[i]), query, fromStart)) where += (where.Length > 0 ? ", " : "") + "статус";
            if (where.Length == 0) continue;
            if (found == 0) PrintHeader();
            PrintRow(i, "  ← збіг: " + where);
            found++;
        }
        Console.WriteLine(found == 0 ? $"За запитом «{query}» нічого не знайдено." : $"Знайдено записів: {found}.");
    }

    static void EditRecord()
    {
        if (!RequireAdmin()) return;
        if (count == 0) { Console.WriteLine("Замовлень поки немає."); return; }
        int idx = FindIndexById(ReadInt("Код замовлення: ", 1, int.MaxValue));
        if (idx < 0) { Console.WriteLine("Такого замовлення немає."); return; }
        Console.WriteLine("Порожній рядок — залишити без змін.");

        string s = Normalize(ReadLineSafe($"Страва [{titles[idx]}]: "));
        if (s.Length >= 2 && s.Length <= 60) titles[idx] = s;
        else if (s.Length > 0) Console.WriteLine("Страву не змінено: від 2 до 60 символів.");
        s = Normalize(ReadLineSafe($"Клієнт [{customers[idx]}]: "));
        if (s.Length > 0)
        {
            if (s.Length <= 30 && LooksLikeName(s)) customers[idx] = s;
            else Console.WriteLine("Клієнта не змінено: лише літери, пробіли, дефіси й апострофи.");
        }

        s = ReadLineSafe($"Статус [{StatusName(orderStatus[idx])}] (Enter — лишити, інакше код): ").Trim();
        if (s.Length > 0)
        {
            if (int.TryParse(s, out int id) && StatusIndex(id) >= 0 && statusActive[StatusIndex(id)])
                orderStatus[idx] = id;
            else
                Console.WriteLine("Статус не змінено: такого активного коду немає.");
        }

        s = ReadLineSafe($"Сума [{costs[idx]}]: ").Trim();
        if (s.Length > 0)
        {
            if (int.TryParse(s, out int cost) && cost >= 0 && cost <= 1000000) costs[idx] = cost;
            else Console.WriteLine("Суму не змінено.");
        }
        Console.WriteLine("Замовлення оновлено.");
    }

    static void DeleteRecord()
    {
        if (!RequireAdmin()) return;
        if (count == 0) { Console.WriteLine("Замовлень поки немає."); return; }
        int idx = FindIndexById(ReadInt("Код замовлення: ", 1, int.MaxValue));
        if (idx < 0) { Console.WriteLine("Такого замовлення немає."); return; }
        for (int i = idx; i < count - 1; i++)   // зсув ліворуч
        {
            ids[i] = ids[i + 1];
            titles[i] = titles[i + 1];
            customers[i] = customers[i + 1];
            orderStatus[i] = orderStatus[i + 1];
            accepted[i] = accepted[i + 1];
            costs[i] = costs[i + 1];
        }
        count--;
        Console.WriteLine("Замовлення видалено.");
    }

    // ---------- зведена таблиця ----------

    // Рядки — статуси довідника, стовпці — місяці.
    // sumMode == false: у комірках кількість замовлень; true: сума вартості.
    static int[,] BuildGrid(bool sumMode)
    {
        int[,] grid = new int[statusCount, 12];
        for (int k = 0; k < count; k++)
        {
            int row = StatusIndex(orderStatus[k]);
            int col = accepted[k].Month - 1;       // місяць 1..12 → індекс 0..11
            if (row >= 0 && col >= 0)
                grid[row, col] += sumMode ? costs[k] : 1;
        }
        return grid;
    }

    static void PrintGrid(int[,] grid, bool sumMode)
    {
        int rows = grid.GetLength(0);
        int cols = grid.GetLength(1);
        if (rows == 0) { Console.WriteLine("Довідник порожній — таблицю будувати нема з чого."); return; }

        Console.WriteLine(sumMode ? "Сума замовлень, грн" : "Кількість замовлень");
        Console.Write($"{"Статус",-20}");
        for (int j = 0; j < cols; j++) Console.Write($"{MonthNames[j],7}");
        Console.WriteLine($"{"Разом",9}");

        int[] colTotals = new int[cols];
        int grandTotal = 0;
        int sumOfRowTotals = 0;
        for (int i = 0; i < rows; i++)
        {
            int rowTotal = 0;                      // свій для кожного рядка
            Console.Write(Fit(statusNames[i], 20));
            for (int j = 0; j < cols; j++)
            {
                Console.Write($"{grid[i, j],7}");
                rowTotal += grid[i, j];
                colTotals[j] += grid[i, j];
            }
            Console.WriteLine($"{rowTotal,9}");    // перенос рядка — після внутрішнього циклу
            sumOfRowTotals += rowTotal;
            grandTotal += rowTotal;
        }

        Console.Write($"{"Разом",-20}");
        int sumOfColTotals = 0;
        for (int j = 0; j < cols; j++)
        {
            Console.Write($"{colTotals[j],7}");
            sumOfColTotals += colTotals[j];
        }
        Console.WriteLine($"{grandTotal,9}");

        Console.WriteLine($"Перевірка: сума підсумків рядків = {sumOfRowTotals}, " +
                          $"сума підсумків стовпців = {sumOfColTotals} — " +
                          (sumOfRowTotals == sumOfColTotals ? "збіглися." : "НЕ збіглися, помилка в обході!"));
    }

    static void PivotMenu()
    {
        Console.WriteLine("1. Кількість замовлень\n2. Сума замовлень");
        int mode = ReadInt("Режим: ", 1, 2);
        PrintGrid(BuildGrid(mode == 2), mode == 2);
    }

    // ---------- тестові дані ----------

    static void FillTestData()
    {
        if (!RequireAdmin()) return;
        if (statusCount > 0 || count > 0) { Console.WriteLine("Сховище не порожнє — тестові дані не додано."); return; }
        AddStatusCore("Нове");
        AddStatusCore("Готується");
        AddStatusCore("У дорозі");
        AddStatusCore("Доставлено");
        AddStatusCore("Скасовано");
        AddRecordCore("Піца Маргарита", "Коваль", 4, new DateTime(2026, 1, 12), 280);
        AddRecordCore("Суші сет Філадельфія", "Шевченко", 4, new DateTime(2026, 1, 25), 540);
        AddRecordCore("Бургер із картоплею", "Бондаренко", 5, new DateTime(2026, 2, 3), 210);
        AddRecordCore("Борщ і вареники", "Мельник", 4, new DateTime(2026, 2, 17), 190);
        AddRecordCore("Паста Карбонара", "Ткаченко", 4, new DateTime(2026, 3, 9), 260);
        AddRecordCore("Шаурма з куркою", "Кравченко", 4, new DateTime(2026, 3, 21), 150);
        AddRecordCore("Піца Пепероні", "Олійник", 3, new DateTime(2026, 3, 28), 300);
        AddRecordCore("Салат Цезар", "Шевчук", 4, new DateTime(2026, 4, 5), 170);
        AddRecordCore("Тірамісу", "Бойко", 5, new DateTime(2026, 5, 14), 120);
        AddRecordCore("Ролл Каліфорнія", "Мороз", 4, new DateTime(2026, 5, 30), 320);
        AddRecordCore("Вок із овочами", "Лисенко", 4, new DateTime(2026, 6, 2), 175);
        AddRecordCore("Стейк рібай із гарніром", "Ковальчук", 4, new DateTime(2026, 11, 11), 690);
        AddRecordCore("Великий сет суші та роли Філадельфія Преміум", "Пилип'юк", 2, new DateTime(2026, 9, 8), 1250);
        AddRecordCore("Лате і круасан", "Гончар", 1, new DateTime(2026, 12, 1), 130);
        Console.WriteLine($"Додано статусів: {statusCount}, замовлень: {count}.");
    }
}
