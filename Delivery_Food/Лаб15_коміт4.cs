using System;
using System.Globalization;
using System.IO;
using System.Text;

// Наскрізний проєкт №20 — «Доставка їжі». Сутність «Замовлення».
// Лабораторна 15: збереження й завантаження даних у текстові файли.
// Тільки масиви фіксованої довжини: без List, LINQ, Array.Sort тощо.
class Program
{
    // ===== Сховище замовлень (паралельні масиви) =====
    const int Capacity = 100;     // скільки комірок виділено — не змінюється
    const int MaxClient = 30;     // тепер довгі значення можна вводити — таблиця їх обріже (Fit)
    const int MaxAddress = 60;
    const int MaxItem = 60;
    const int MaxCourier = 20;

    static int[] ids = new int[Capacity];              // номер
    static string[] clients = new string[Capacity];    // клієнт
    static string[] addresses = new string[Capacity];  // адреса
    static string[] items = new string[Capacity];      // склад замовлення
    static double[] amounts = new double[Capacity];    // сума
    static string[] couriers = new string[Capacity];   // кур'єр
    static string[] acceptedAt = new string[Capacity]; // час прийняття, «ГГ:хх»
    static string[] deliveredAt = new string[Capacity];// час доставки, «ГГ:хх»
    static int[] statusIds = new int[Capacity];        // код статусу з довідника
    static int count = 0;                              // скільки комірок зайнято
    static int nextId = 1;                             // наступний номер замовлення

    // ===== Довідник «Статус» =====
    const int StatusCapacity = 20;
    const int MaxStatus = 12;
    static int[] stIds = new int[StatusCapacity];
    static string[] stNames = new string[StatusCapacity];
    static bool[] stActive = new bool[StatusCapacity];
    static int stCount = 0;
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

    // ===== Файли даних =====
    const string OrdersFile = "orders.txt";
    const string StatusesFile = "statuses.txt";
    const string UsersFile = "users.txt";
    static bool dirty = false;   // є зміни, яких ще немає у файлах

    const int PivotCols = 8;   // скільки кур'єрів вміщує зведена таблиця

    static void Main()
    {
        Console.OutputEncoding = Encoding.UTF8;
        Console.InputEncoding = Encoding.UTF8;
        CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("uk-UA");

        ShowDataPaths();
        LoadAll();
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
            else if (choice == "0")
            {
                if (dirty && ReadYesNo("Є незбережені зміни. Зберегти? (т/н): ")) SaveAll();
                return;
            }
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
        Console.WriteLine("1. Показати замовлення");
        if (IsAdmin()) Console.WriteLine("2. Додати замовлення");
        Console.WriteLine("3. Пошук за клієнтом");
        if (IsAdmin()) Console.WriteLine("4. Змінити замовлення");
        if (IsAdmin()) Console.WriteLine("5. Видалити замовлення");
        Console.WriteLine("6. Зведена таблиця");
        if (IsAdmin()) Console.WriteLine("7. Довідник «Статус»");
        Console.WriteLine("8. Пошук по всіх полях");
        Console.WriteLine("9. Дослід із кодами символів");
        Console.WriteLine("h. Відбиток рядка (дослід)");
        Console.WriteLine("s. Зберегти дані у файли");
        if (IsAdmin()) Console.WriteLine("l. Завантажити дані з файлів");
        Console.WriteLine("p. Змінити пароль");
        if (IsAdmin()) Console.WriteLine("u. Користувачі");
        if (IsAdmin()) Console.WriteLine("d. Демо-дані");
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
                case "1": PrintOrders(); break;
                case "2": AddOrder(); break;
                case "3": SearchByClient(); break;
                case "4": EditOrder(); break;
                case "5": DeleteOrder(); break;
                case "6": PivotMenu(); break;
                case "7": StatusMenu(); break;
                case "8": SearchAnywhere(); break;
                case "9": CharExperiment(); break;
                case "h": HashExperiment(); break;
                case "s": SaveAll(); break;
                case "l": LoadMenu(); break;
                case "p": ChangePassword(); break;
                case "u": ShowUsers(); break;
                case "d": FillDemoData(); break;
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
        if (line == null) Environment.Exit(0);                  // кінець введення
        if (Console.IsInputRedirected) Console.WriteLine(line); // для протоколу виконання
        return line;
    }

    // Питає текст завдовжки від 2 до maxLength символів
    static string ReadText(string prompt, int maxLength)
    {
        while (true)
        {
            string text = Normalize(ReadLineSafe(prompt));
            if (text.Length < 2)
            {
                Console.WriteLine("Помилка: потрібно щонайменше 2 символи.");
                continue;
            }
            if (text.Length > maxLength)
            {
                Console.WriteLine($"Помилка: не більше {maxLength} символів.");
                continue;
            }
            if (text.Contains(";"))
            {
                Console.WriteLine("Помилка: символ «;» не можна, він розділяє поля у файлі.");
                continue;
            }
            return text;
        }
    }

    // Ім'я або прізвище: лише літери, пробіли, дефіси й апострофи; щонайменше дві літери.
    static string ReadName(string prompt, int maxLength)
    {
        while (true)
        {
            string text = ReadText(prompt, maxLength);
            if (LooksLikeName(text)) return text;
            Console.WriteLine("Помилка: лише літери, пробіли, дефіси й апострофи (щонайменше дві літери).");
        }
    }

    // Адреса або склад замовлення: цифри й розділові знаки можна, але літер має бути щонайменше дві.
    static string ReadWithLetters(string prompt, int maxLength)
    {
        while (true)
        {
            string text = ReadText(prompt, maxLength);
            if (CountLetters(text) >= 2) return text;
            Console.WriteLine("Помилка: потрібно щонайменше дві літери.");
        }
    }

    static int ReadInt(string prompt, int min, int max)
    {
        while (true)
        {
            if (!int.TryParse(ReadLineSafe(prompt).Trim(), out int value))
            {
                Console.WriteLine("Помилка: потрібно ввести ціле число.");
                continue;
            }
            if (value < min || value > max)
            {
                Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                continue;
            }
            return value;
        }
    }

    // Приймає і кому, і крапку як роздільник дробової частини
    static bool TryParseDouble(string s, out double value)
    {
        return double.TryParse(s.Trim().Replace(',', '.'), NumberStyles.Float,
                               CultureInfo.InvariantCulture, out value);
    }

    static double ReadDouble(string prompt, double min, double max)
    {
        while (true)
        {
            if (!TryParseDouble(ReadLineSafe(prompt), out double value))
            {
                Console.WriteLine("Помилка: потрібно ввести число, наприклад 2,5.");
                continue;
            }
            if (value < min || value > max)
            {
                Console.WriteLine($"Помилка: число має бути від {min} до {max}.");
                continue;
            }
            return value;
        }
    }

    // Чи є рядок часом у форматі «ГГ:хх» (00:00–23:59)
    static bool IsTime(string s)
    {
        if (s.Length != 5 || s[2] != ':') return false;
        if (!char.IsDigit(s[0]) || !char.IsDigit(s[1]) || !char.IsDigit(s[3]) || !char.IsDigit(s[4])) return false;
        int h = (s[0] - '0') * 10 + (s[1] - '0');
        int m = (s[3] - '0') * 10 + (s[4] - '0');
        return h <= 23 && m <= 59;
    }

    static int ToMinutes(string time)
    {
        return ((time[0] - '0') * 10 + (time[1] - '0')) * 60 + (time[3] - '0') * 10 + (time[4] - '0');
    }

    static string ReadTime(string prompt)
    {
        while (true)
        {
            string s = ReadLineSafe(prompt).Trim();
            if (IsTime(s)) return s;
            Console.WriteLine("Помилка: потрібен час у форматі ГГ:хх, наприклад 12:45.");
        }
    }

    static string ReadDeliveryTime(string accepted)
    {
        while (true)
        {
            string s = ReadTime("Час доставки (ГГ:хх): ");
            if (ToMinutes(s) >= ToMinutes(accepted)) return s;
            Console.WriteLine("Помилка: час доставки не може бути раніше за час прийняття.");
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

    static int CountLetters(string value)
    {
        int letters = 0;
        for (int i = 0; i < value.Length; i++)
            if (char.IsLetter(value[i])) letters++;
        return letters;
    }

    // Перевірка за змістом: літери, пробіл, дефіс, апостроф (звичайний і типографський).
    static bool LooksLikeName(string value)
    {
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            if (!char.IsLetter(c) && c != ' ' && c != '-' && c != '\'' && c != '’') return false;
        }
        return CountLetters(value) >= 2;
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
        string login = ReadText("Логін: ", 20);
        if (login.Length < 3)
        {
            Console.WriteLine("Логін закороткий: щонайменше 3 символи.");
            return false;
        }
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
        fullNames[userCount] = ReadName("Прізвище та ім'я: ", 40);
        roles[userCount] = RoleUser;                 // роль завжди «користувач»
        userActive[userCount] = true;
        userCount++;
        nextUserId++;
        dirty = true;
        Console.WriteLine($"Користувача {login} створено.");
        return true;
    }

    // Повертає індекс користувача або -1. Одне повідомлення на всі причини відмови.
    static int Login()
    {
        string login = ReadText("Логін: ", 20);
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
        dirty = true;
        Console.WriteLine("Пароль змінено.");
    }

    static void ShowUsers()
    {
        if (!RequireAdmin()) return;
        Console.WriteLine($"{"Код",4} {"Логін",-12} {"Відбиток",12} {"Ім'я",-20} {"Роль",-14}");
        for (int i = 0; i < userCount; i++)
            Console.WriteLine($"{userIds[i],4} {Fit(logins[i], 12)} {hashes[i],12} {Fit(fullNames[i], 20)} {roles[i],-14}");
    }

    // ---------- файли ----------

    // Повний шлях до файлу даних: у папці програми (bin\Debug\net8.0), а не поруч із кодом
    static string PathTo(string name)
    {
        return Path.Combine(AppContext.BaseDirectory, name);
    }

    static void ShowDataPaths()
    {
        Console.WriteLine("Файли даних лежать тут:");
        Console.WriteLine("  " + PathTo(OrdersFile));
        Console.WriteLine("  " + PathTo(StatusesFile));
        Console.WriteLine("  " + PathTo(UsersFile));
    }

    static bool ReadYesNo(string prompt)
    {
        while (true)
        {
            string answer = ReadLineSafe(prompt).Trim().ToLower();
            if (answer == "т" || answer == "так" || answer == "y" || answer == "yes") return true;
            if (answer == "н" || answer == "ні" || answer == "n" || answer == "no") return false;
            Console.WriteLine("Відповідайте «т» або «н».");
        }
    }

    // Дробове завжди з крапкою, незалежно від мови системи
    static string Num(double value)
    {
        return value.ToString(CultureInfo.InvariantCulture);
    }

    // Єдине місце запису: програма не падає, якщо файл недоступний
    static bool WriteLines(string path, string[] lines, string successMessage)
    {
        try
        {
            File.WriteAllLines(path, lines, Encoding.UTF8);
            Console.WriteLine(successMessage);
            return true;
        }
        catch (IOException e)
        {
            Console.WriteLine($"Не вдалося зберегти {Path.GetFileName(path)}: {e.Message}");
        }
        catch (UnauthorizedAccessException e)
        {
            Console.WriteLine($"Не вдалося зберегти {Path.GetFileName(path)}: {e.Message}");
        }
        return false;
    }

    // Рядок файлу: номер;клієнт;адреса;склад;сума;кур'єр;прийняття;доставка;код статусу
    static bool SaveOrders()
    {
        string[] lines = new string[count];           // розміром count, а не Capacity
        for (int i = 0; i < count; i++)
        {
            lines[i] = ids[i] + ";" + clients[i] + ";" + addresses[i] + ";" + items[i] + ";"
                     + Num(amounts[i]) + ";" + couriers[i] + ";" + acceptedAt[i] + ";"
                     + deliveredAt[i] + ";" + statusIds[i];
        }
        return WriteLines(PathTo(OrdersFile), lines, $"Збережено замовлень: {count}.");
    }

    // Рядок файлу: код;назва;1/0 (активний)
    static bool SaveStatuses()
    {
        string[] lines = new string[stCount];
        for (int i = 0; i < stCount; i++)
            lines[i] = stIds[i] + ";" + stNames[i] + ";" + (stActive[i] ? "1" : "0");
        return WriteLines(PathTo(StatusesFile), lines, $"Збережено статусів: {stCount}.");
    }

    // Рядок файлу: код;логін;відбиток пароля;прізвище та ім'я;роль;1/0 (активний)
    static bool SaveUsers()
    {
        string[] lines = new string[userCount];
        for (int i = 0; i < userCount; i++)
            lines[i] = userIds[i] + ";" + logins[i] + ";" + hashes[i] + ";" + fullNames[i] + ";"
                     + roles[i] + ";" + (userActive[i] ? "1" : "0");
        return WriteLines(PathTo(UsersFile), lines, $"Збережено користувачів: {userCount}.");
    }

    // Зберігає всі три файли; ознаку змін скидає, лише якщо збереглося все
    static void SaveAll()
    {
        bool ok1 = SaveStatuses();
        bool ok2 = SaveOrders();
        bool ok3 = SaveUsers();
        if (ok1 && ok2 && ok3) dirty = false;
    }

    // Наступний вільний номер: найбільший наявний + 1
    static int NextAfter(int[] array, int n)
    {
        int max = 0;
        for (int i = 0; i < n; i++)
            if (array[i] > max) max = array[i];
        return max + 1;
    }

    static void ReportLoaded(string what, int loaded, int bad)
    {
        Console.WriteLine($"Завантажено {what}: {loaded}" + (bad > 0 ? $" (пропущено битих рядків: {bad})" : "") + ".");
    }

    static void LoadStatuses()
    {
        string path = PathTo(StatusesFile);
        if (!File.Exists(path))
        {
            Console.WriteLine($"Файл {StatusesFile} не знайдено, починаємо з порожнього довідника.");
            return;
        }
        string[] lines = File.ReadAllLines(path, Encoding.UTF8);
        stCount = 0;                                   // інакше записи подвояться
        int bad = 0;
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].Trim().Length == 0) continue; // порожній рядок — не запис
            if (stCount == StatusCapacity)
            {
                Console.WriteLine("Увага: у файлі більше статусів, ніж вміщає довідник; зайве проігноровано.");
                break;
            }
            string[] parts = lines[i].Split(';');
            if (parts.Length != 3 || !int.TryParse(parts[0], out int id) || id < 1
                || parts[1].Trim().Length == 0 || (parts[2] != "0" && parts[2] != "1"))
            {
                bad++;
                continue;
            }
            stIds[stCount] = id;
            stNames[stCount] = parts[1].Trim();
            stActive[stCount] = parts[2] == "1";
            stCount++;
        }
        nextStatusId = NextAfter(stIds, stCount);
        ReportLoaded("статусів", stCount, bad);
    }

    static void LoadOrders()
    {
        string path = PathTo(OrdersFile);
        if (!File.Exists(path))
        {
            Console.WriteLine($"Файл {OrdersFile} не знайдено, починаємо з порожнього сховища.");
            return;
        }
        string[] lines = File.ReadAllLines(path, Encoding.UTF8);
        count = 0;                                     // інакше записи подвояться
        int bad = 0;
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].Trim().Length == 0) continue; // останній порожній рядок — не запис
            if (count == Capacity)
            {
                Console.WriteLine("Увага: у файлі більше замовлень, ніж вміщає сховище; зайве проігноровано.");
                break;
            }
            string[] parts = lines[i].Split(';');
            if (parts.Length != 9)                     // неповний рядок — пропускаємо
            {
                bad++;
                continue;
            }
            if (!int.TryParse(parts[0], out int id) || id < 1
                || parts[1].Trim().Length == 0 || parts[2].Trim().Length == 0
                || parts[3].Trim().Length == 0 || parts[5].Trim().Length == 0
                || !double.TryParse(parts[4], NumberStyles.Float, CultureInfo.InvariantCulture, out double amount)
                || amount < 0 || amount > 99999
                || !IsTime(parts[6]) || !IsTime(parts[7]) || ToMinutes(parts[7]) < ToMinutes(parts[6])
                || !int.TryParse(parts[8], out int status) || StatusIndex(status) < 0)
            {
                bad++;
                continue;
            }
            ids[count] = id;
            clients[count] = parts[1].Trim();
            addresses[count] = parts[2].Trim();
            items[count] = parts[3].Trim();
            amounts[count] = amount;
            couriers[count] = parts[5].Trim();
            acceptedAt[count] = parts[6];
            deliveredAt[count] = parts[7];
            statusIds[count] = status;
            count++;
        }
        nextId = NextAfter(ids, count);
        ReportLoaded("замовлень", count, bad);
    }

    // Користувачів читаємо порціями: StreamReader, блок using закриє файл навіть при помилці
    static void LoadUsers()
    {
        string path = PathTo(UsersFile);
        if (!File.Exists(path))
        {
            Console.WriteLine($"Файл {UsersFile} не знайдено, користувачів поки немає.");
            return;
        }
        userCount = 0;
        int bad = 0;
        using (StreamReader reader = new StreamReader(path, Encoding.UTF8))
        {
            string line;
            while ((line = reader.ReadLine()) != null)
            {
                if (line.Trim().Length == 0) continue;
                if (userCount == UserCapacity)
                {
                    Console.WriteLine("Увага: у файлі більше користувачів, ніж вміщає сховище; зайве проігноровано.");
                    break;
                }
                string[] parts = line.Split(';');
                if (parts.Length != 6 || !int.TryParse(parts[0], out int id) || id < 1
                    || parts[1].Trim().Length == 0 || !int.TryParse(parts[2], out int hash)
                    || parts[3].Trim().Length == 0 || (parts[4] != RoleAdmin && parts[4] != RoleUser)
                    || (parts[5] != "0" && parts[5] != "1"))
                {
                    bad++;
                    continue;
                }
                userIds[userCount] = id;
                logins[userCount] = parts[1].Trim();
                hashes[userCount] = hash;
                fullNames[userCount] = parts[3].Trim();
                roles[userCount] = parts[4];
                userActive[userCount] = parts[5] == "1";
                userCount++;
            }
        }
        nextUserId = NextAfter(userIds, userCount);
        ReportLoaded("користувачів", userCount, bad);
    }

    // Порядок важливий: спершу довідник, потім замовлення (їхні коди звіряються з довідником)
    static void LoadAll()
    {
        LoadStatuses();
        LoadOrders();
        LoadUsers();
        dirty = false;
    }

    // Пункт меню «Завантажити»: після завантаження перевіряємо, чи є ще той, хто увійшов
    static void LoadMenu()
    {
        if (!RequireAdmin()) return;
        if (dirty && !ReadYesNo("Незбережені зміни буде втрачено. Продовжити? (т/н): ")) return;
        string who = logins[currentUser];
        LoadAll();
        EnsureFirstAdmin();
        currentUser = -1;
        for (int i = 0; i < userCount; i++)
            if (logins[i] == who) currentUser = i;
        if (currentUser < 0) Console.WriteLine("Вашого облікового запису у файлі немає — сеанс завершено.");
    }

    // ---------- довідник «Статус» ----------

    static int StatusIndex(int id)
    {
        for (int i = 0; i < stCount; i++)
            if (stIds[i] == id) return i;
        return -1;
    }

    static string StatusName(int id)
    {
        int i = StatusIndex(id);
        return i >= 0 ? stNames[i] : "(невідомий)";
    }

    static int ActiveStatusCount()
    {
        int n = 0;
        for (int i = 0; i < stCount; i++)
            if (stActive[i]) n++;
        return n;
    }

    // Додає статус; false, якщо довідник заповнений або назва вже є.
    static bool AddStatusCore(string name)
    {
        if (stCount == StatusCapacity) return false;
        for (int i = 0; i < stCount; i++)
            if (stNames[i].ToLower() == name.ToLower()) return false;
        stIds[stCount] = nextStatusId;
        stNames[stCount] = name;
        stActive[stCount] = true;
        stCount++;
        nextStatusId++;
        dirty = true;
        return true;
    }

    static void AddStatus()
    {
        if (stCount == StatusCapacity)
        {
            Console.WriteLine("Довідник заповнений.");
            return;
        }
        string name = ReadName("Назва статусу: ", MaxStatus);
        if (AddStatusCore(name))
            Console.WriteLine($"Статус «{name}» додано.");
        else
            Console.WriteLine("Такий статус уже є.");
    }

    static void ShowStatuses()
    {
        if (stCount == 0)
        {
            Console.WriteLine("Довідник порожній.");
            return;
        }
        Console.WriteLine($"{"Код",4} {"Назва",-12} {"Стан",-10}");
        for (int i = 0; i < stCount; i++)
            Console.WriteLine($"{stIds[i],4} {stNames[i],-12} {(stActive[i] ? "активний" : "вимкнений"),-10}");
    }

    static void SetStatusActive(bool active)
    {
        if (stCount == 0) { Console.WriteLine("Довідник порожній."); return; }
        ShowStatuses();
        int id = ReadInt("Код статусу: ", 1, int.MaxValue);
        int idx = StatusIndex(id);
        if (idx < 0) { Console.WriteLine("Такого коду немає."); return; }
        if (stActive[idx] == active)
        {
            Console.WriteLine(active ? "Він уже активний." : "Він уже вимкнений.");
            return;
        }
        stActive[idx] = active;
        dirty = true;
        Console.WriteLine(active ? "Статус увімкнено." : "Статус вимкнено (старі замовлення зберігають назву).");
    }

    static void StatusMenu()
    {
        if (!RequireAdmin()) return;
        while (true)
        {
            Console.WriteLine("\n--- Довідник «Статус» ---");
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

    // Показує активні статуси й просить вибрати код.
    static int ChooseStatus()
    {
        Console.WriteLine("Доступні статуси:");
        for (int i = 0; i < stCount; i++)
            if (stActive[i]) Console.WriteLine($"  {stIds[i]}. {stNames[i]}");
        while (true)
        {
            int id = ReadInt("Код статусу: ", 1, int.MaxValue);
            int idx = StatusIndex(id);
            if (idx >= 0 && stActive[idx]) return id;
            Console.WriteLine("Такого активного статусу немає.");
        }
    }

    // ---------- замовлення ----------

    // Єдине місце, де заповнюються всі масиви. Повертає false, якщо сховище заповнене
    static bool StoreOrder(string client, string address, string item, double amount,
        string courier, string accepted, string delivered, int status)
    {
        if (count == Capacity)
        {
            return false;
        }
        ids[count] = nextId;
        clients[count] = client;
        addresses[count] = address;
        items[count] = item;
        amounts[count] = amount;
        couriers[count] = courier;
        acceptedAt[count] = accepted;
        deliveredAt[count] = delivered;
        statusIds[count] = status;
        count++;     // лічильники збільшуємо лише після присвоєнь
        nextId++;
        dirty = true;
        return true;
    }

    static int FindIndexById(int id)
    {
        for (int i = 0; i < count; i++)
            if (ids[i] == id) return i;
        return -1;
    }

    // Додає замовлення: спершу збирає всі поля в локальні змінні, потім записує в масиви
    static void AddOrder()
    {
        if (!RequireAdmin()) return;
        if (count == Capacity)
        {
            Console.WriteLine("Сховище заповнене, видаліть щось зайве.");
            return;
        }
        if (ActiveStatusCount() == 0)
        {
            Console.WriteLine("Немає активних статусів. Спершу додайте їх у довіднику (пункт 7).");
            return;
        }
        string client = ReadName("Клієнт: ", MaxClient);
        string address = ReadWithLetters("Адреса: ", MaxAddress);
        string item = ReadWithLetters("Склад замовлення: ", MaxItem);
        double amount = ReadDouble("Сума, грн (0–99999): ", 0, 99999);
        string courier = ReadName("Кур'єр: ", MaxCourier);
        string accepted = ReadTime("Час прийняття (ГГ:хх): ");
        string delivered = ReadDeliveryTime(accepted);
        int status = ChooseStatus();
        StoreOrder(client, address, item, amount, courier, accepted, delivered, status);
        Console.WriteLine($"Додано замовлення №{ids[count - 1]}.");
    }

    // Друкує шапку таблиці замовлень
    static void PrintTableHeader()
    {
        Console.WriteLine("{0,-4}{1,-14}{2,-18}{3,-20}{4,9} {5,-10}{6,7}{7,9} {8,-11}",
            "№", "Клієнт", "Адреса", "Склад", "Сума", "Кур'єр", "Прийом", "Доставка", "Статус");
        Console.WriteLine(new string('-', 104));
    }

    // Друкує один рядок таблиці — замовлення з індексом i (замість коду — назва статусу)
    static void PrintOrderRow(int i, string note = "")
    {
        Console.WriteLine("{0,-4}{1,-14}{2,-18}{3,-20}{4,9:F2} {5,-10}{6,7}{7,9} {8,-11}{9}",
            ids[i], Fit(clients[i], 13), Fit(addresses[i], 17), Fit(items[i], 19), amounts[i],
            Fit(couriers[i], 9), acceptedAt[i], deliveredAt[i], StatusName(statusIds[i]), note);
    }

    // Показує всі замовлення таблицею й кількість під нею
    static void PrintOrders()
    {
        if (count == 0)
        {
            Console.WriteLine("Замовлень поки немає.");
            return;
        }
        PrintTableHeader();
        for (int i = 0; i < count; i++)   // до count, а не до ids.Length
        {
            PrintOrderRow(i);
        }
        Console.WriteLine($"\nЗамовлень: {count}.");
        Console.WriteLine();
        PrintCourierAverages();
    }

    static bool IsFirstOccurrence(string[] array, int index)
    {
        for (int j = 0; j < index; j++)
            if (array[j] == array[index]) return false;
        return true;
    }

    // Повертає середній час доставки (хв) одного кур'єра. Нічого не виводить.
    // Якщо в кур'єра немає замовлень, повертає 0, а не ділить на нуль
    static double AverageDeliveryMinutes(string[] couriers, string[] acceptedAt,
        string[] deliveredAt, int count, string courier)
    {
        double sum = 0;
        int n = 0;
        for (int i = 0; i < count; i++)
        {
            if (couriers[i] == courier)
            {
                sum += ToMinutes(deliveredAt[i]) - ToMinutes(acceptedAt[i]);
                n++;
            }
        }
        return n > 0 ? sum / n : 0;
    }

    // Виводить середній час доставки по кожному кур'єру
    static void PrintCourierAverages()
    {
        Console.WriteLine("Середній час доставки по кур'єрах:");
        for (int i = 0; i < count; i++)
        {
            if (IsFirstOccurrence(couriers, i))
            {
                double average = AverageDeliveryMinutes(couriers, acceptedAt, deliveredAt, count, couriers[i]);
                Console.WriteLine("  {0,-10}{1,6:F1} хв", Fit(couriers[i], 9), average);
            }
        }
    }

    static void SearchByClient()
    {
        string query = Normalize(ReadLineSafe("Частина імені клієнта: "));
        if (query.Length == 0) { Console.WriteLine("Нічого шукати."); return; }
        int found = 0;
        for (int i = 0; i < count; i++)
        {
            if (clients[i].IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (found == 0) PrintTableHeader();
                PrintOrderRow(i);
                found++;
            }
        }
        Console.WriteLine(found == 0 ? $"За запитом «{query}» нічого не знайдено." : $"Знайдено замовлень: {found}.");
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
            if (Matches(clients[i], query, fromStart)) where = "клієнт";
            if (Matches(addresses[i], query, fromStart)) where += (where.Length > 0 ? ", " : "") + "адреса";
            if (Matches(items[i], query, fromStart)) where += (where.Length > 0 ? ", " : "") + "склад";
            if (Matches(couriers[i], query, fromStart)) where += (where.Length > 0 ? ", " : "") + "кур'єр";
            if (Matches(StatusName(statusIds[i]), query, fromStart)) where += (where.Length > 0 ? ", " : "") + "статус";
            if (where.Length == 0) continue;
            if (found == 0) PrintTableHeader();
            PrintOrderRow(i, "  ← збіг: " + where);
            found++;
        }
        Console.WriteLine(found == 0 ? $"За запитом «{query}» нічого не знайдено." : $"Знайдено замовлень: {found}.");
    }

    static void EditOrder()
    {
        if (!RequireAdmin()) return;
        if (count == 0) { Console.WriteLine("Замовлень поки немає."); return; }
        int idx = FindIndexById(ReadInt("Номер замовлення: ", 1, int.MaxValue));
        if (idx < 0) { Console.WriteLine("Такого замовлення немає."); return; }
        Console.WriteLine("Порожній рядок — залишити без змін.");

        string s = Normalize(ReadLineSafe($"Клієнт [{clients[idx]}]: "));
        if (s.Length > 0)
        {
            if (s.Length <= MaxClient && LooksLikeName(s)) clients[idx] = s;
            else Console.WriteLine("Клієнта не змінено: лише літери, пробіли, дефіси й апострофи.");
        }

        s = Normalize(ReadLineSafe($"Адреса [{addresses[idx]}]: "));
        if (s.Length > 0)
        {
            if (s.Length <= MaxAddress && CountLetters(s) >= 2 && !s.Contains(";")) addresses[idx] = s;
            else Console.WriteLine("Адресу не змінено: потрібно дві літери й не більше " + MaxAddress + " символів.");
        }

        s = Normalize(ReadLineSafe($"Склад [{items[idx]}]: "));
        if (s.Length > 0)
        {
            if (s.Length <= MaxItem && CountLetters(s) >= 2 && !s.Contains(";")) items[idx] = s;
            else Console.WriteLine("Склад не змінено: потрібно дві літери й не більше " + MaxItem + " символів.");
        }

        s = ReadLineSafe($"Сума [{amounts[idx]:F2}]: ").Trim();
        if (s.Length > 0)
        {
            if (TryParseDouble(s, out double a) && a >= 0 && a <= 99999) amounts[idx] = a;
            else Console.WriteLine("Суму не змінено.");
        }

        s = ReadLineSafe($"Статус [{StatusName(statusIds[idx])}] (Enter — лишити, інакше код): ").Trim();
        if (s.Length > 0)
        {
            if (int.TryParse(s, out int id) && StatusIndex(id) >= 0 && stActive[StatusIndex(id)])
                statusIds[idx] = id;
            else
                Console.WriteLine("Статус не змінено: такого активного коду немає.");
        }
        dirty = true;
        Console.WriteLine("Замовлення оновлено.");
    }

    static void DeleteOrder()
    {
        if (!RequireAdmin()) return;
        if (count == 0) { Console.WriteLine("Замовлень поки немає."); return; }
        int idx = FindIndexById(ReadInt("Номер замовлення: ", 1, int.MaxValue));
        if (idx < 0) { Console.WriteLine("Такого замовлення немає."); return; }
        for (int i = idx; i < count - 1; i++)   // зсув ліворуч
        {
            ids[i] = ids[i + 1];
            clients[i] = clients[i + 1];
            addresses[i] = addresses[i + 1];
            items[i] = items[i + 1];
            amounts[i] = amounts[i + 1];
            couriers[i] = couriers[i + 1];
            acceptedAt[i] = acceptedAt[i + 1];
            deliveredAt[i] = deliveredAt[i + 1];
            statusIds[i] = statusIds[i + 1];
        }
        count--;
        dirty = true;
        Console.WriteLine("Замовлення видалено.");
    }

    // ---------- зведена таблиця ----------

    // Збирає в names різних кур'єрів (не більше PivotCols) і повертає їх кількість
    static int CollectCouriers(string[] names)
    {
        int n = 0;
        for (int i = 0; i < count; i++)
        {
            if (IsFirstOccurrence(couriers, i) && n < PivotCols)
            {
                names[n] = couriers[i];
                n++;
            }
        }
        return n;
    }

    static int IndexInNames(string[] names, int n, string value)
    {
        for (int j = 0; j < n; j++)
            if (names[j] == value) return j;
        return -1;
    }

    // Рядки — статуси довідника, стовпці — кур'єри.
    // sumMode == false: у комірках кількість замовлень; true: сума, грн.
    static double[,] BuildGrid(bool sumMode, string[] names, int n)
    {
        double[,] grid = new double[stCount, n];
        for (int k = 0; k < count; k++)
        {
            int row = StatusIndex(statusIds[k]);
            int col = IndexInNames(names, n, couriers[k]);
            if (row >= 0 && col >= 0)             // захист від невідомого статусу й «зайвого» кур'єра
                grid[row, col] += sumMode ? amounts[k] : 1;
        }
        return grid;
    }

    static void PrintGrid(double[,] grid, string[] names, bool sumMode)
    {
        int rows = grid.GetLength(0);
        int cols = grid.GetLength(1);
        if (rows == 0 || cols == 0) { Console.WriteLine("Немає даних для таблиці (порожній довідник або немає замовлень)."); return; }

        string fmt = sumMode ? "F2" : "F0";
        Console.WriteLine(sumMode ? "Сума замовлень, грн" : "Кількість замовлень");
        Console.Write($"{"Статус",-12}");
        for (int j = 0; j < cols; j++) Console.Write($"{Fit(names[j], 10),11}");
        Console.WriteLine($"{"Разом",12}");

        double[] colTotals = new double[cols];
        double grandTotal = 0;
        double sumOfRowTotals = 0;
        for (int i = 0; i < rows; i++)
        {
            double rowTotal = 0;                   // свій для кожного рядка
            Console.Write(Fit(stNames[i], 12));
            for (int j = 0; j < cols; j++)
            {
                Console.Write($"{grid[i, j].ToString(fmt),11}");
                rowTotal += grid[i, j];
                colTotals[j] += grid[i, j];
            }
            Console.WriteLine($"{rowTotal.ToString(fmt),12}");   // перенос рядка — після внутрішнього циклу
            sumOfRowTotals += rowTotal;
            grandTotal += rowTotal;
        }

        Console.Write($"{"Разом",-12}");
        double sumOfColTotals = 0;
        for (int j = 0; j < cols; j++)
        {
            Console.Write($"{colTotals[j].ToString(fmt),11}");
            sumOfColTotals += colTotals[j];
        }
        Console.WriteLine($"{grandTotal.ToString(fmt),12}");

        bool same = Math.Abs(sumOfRowTotals - sumOfColTotals) < 0.005;
        Console.WriteLine($"Перевірка: сума підсумків рядків = {sumOfRowTotals.ToString(fmt)}, " +
                          $"сума підсумків стовпців = {sumOfColTotals.ToString(fmt)} — " +
                          (same ? "збіглися." : "НЕ збіглися, помилка в обході!"));
    }

    static void PivotMenu()
    {
        Console.WriteLine("1. Кількість замовлень\n2. Сума замовлень");
        int mode = ReadInt("Режим: ", 1, 2);
        string[] names = new string[PivotCols];
        int n = CollectCouriers(names);
        PrintGrid(BuildGrid(mode == 2, names, n), names, mode == 2);
    }

    // ---------- демо-дані ----------

    static void FillDemoData()
    {
        if (!RequireAdmin()) return;
        if (stCount > 0 || count > 0) { Console.WriteLine("Сховище не порожнє — демо-дані не додано."); return; }
        AddStatusCore("прийнято");
        AddStatusCore("готується");
        AddStatusCore("в дорозі");
        AddStatusCore("доставлено");
        StoreOrder("Олена Мельник", "вул. Шевченка, 12", "Піца Маргарита", 285.00, "Андрій", "12:10", "12:45", 4);
        StoreOrder("Ігор Коваль", "просп. Миру, 5", "Суші-сет, кола", 540.50, "Марія", "12:30", "13:15", 4);
        StoreOrder("Наталія Бойко", "Лесі Українки, 8", "Борщ, пампушки", 210.00, "Андрій", "13:05", "13:40", 3);
        StoreOrder("Петро Шевчук", "Грушевського, 3", "Бургер, фрі", 320.00, "Марія", "13:20", "13:50", 3);
        StoreOrder("Оксана Лис", "пров. Тихий, 7", "Салат Цезар", 175.00, "Дмитро", "13:40", "14:05", 2);
        StoreOrder("Тарас Гнатюк", "вул. Садова, 21", "Вареники, сметана", 195.50, "Дмитро", "14:00", "14:40", 1);
        Console.WriteLine($"Додано статусів: {stCount}, тестових замовлень: {count}.");
    }
}
