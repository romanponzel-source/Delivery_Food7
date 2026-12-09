using System;
using System.Globalization;
using System.Text;

namespace FoodDelivery
{
    internal class Program
    {
        const double BaseFee = 30;     // фіксована плата за виклик, грн
        const double PerKm = 8;        // ціна за кілометр, грн
        const double NightRate = 1.25; // нічний тариф дорожчий на 25%

        const int MaxRows = 20; // найбільше кур'єрів
        const int MaxCols = 7;  // у тижні сім днів
        static readonly string[] Days = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Нд" };

        const int Capacity = 100;   // скільки комірок виділено — не змінюється
        const int MaxClient = 13;   // найбільша довжина тексту — за шириною стовпця
        const int MaxAddress = 17;
        const int MaxItem = 19;
        const int MaxCourier = 9;
        const int MaxId = 100000;   // межа для номера замовлення при пошуку

        // Паралельні масиви: значення одного замовлення лежать під однаковим індексом
        static int[] ids = new int[Capacity];            // номер
        static string[] clients = new string[Capacity];  // клієнт
        static string[] addresses = new string[Capacity];// адреса
        static string[] items = new string[Capacity];    // склад замовлення
        static double[] amounts = new double[Capacity];  // сума
        static string[] couriers = new string[Capacity]; // кур'єр
        static string[] acceptedAt = new string[Capacity];  // час прийняття, «ГГ:хх»
        static string[] deliveredAt = new string[Capacity]; // час доставки, «ГГ:хх»
        static int[] statusIds = new int[Capacity];      // код статусу (1–4)
        static int count = 0;   // скільки комірок зайнято
        static int nextId = 1;  // наступний номер замовлення

        // Головний цикл меню: програма працює, поки користувач сам не вибере «0»
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;

            bool running = true;
            while (running)
            {
                ShowMenu();

                // Читаємо рядок, а не число: Enter чи літера не обвалять програму
                string choice = Console.ReadLine()?.Trim();
                Console.WriteLine();

                switch (choice)
                {
                    case "1": PrintOrders(); Pause(); break;
                    case "2": AddOrder(); Pause(); break;
                    case "3": FindOrders(); Pause(); break;
                    case "4": EditOrder(); Pause(); break;
                    case "5": DeleteOrder(); Pause(); break;
                    case "6": ShowSummary(); Pause(); break;
                    case "7": FillDemoData(); Pause(); break;
                    case "8": ShowAbout(); Pause(); break;
                    case "9": ShowCostTable(); Pause(); break;
                    case "10": ShowCouriersTable(); Pause(); break;
                    case "0":
                        running = false; // єдиний спосіб вийти з циклу
                        break;
                    default:
                        Console.WriteLine("Немає такого пункту. Спробуйте ще раз.");
                        Pause();
                        break;
                }
            }

            Console.WriteLine("До побачення.");
        }

        // Виводить головне меню
        static void ShowMenu()
        {
            Console.WriteLine("=== Доставка їжі ===");
            Console.WriteLine("1 — показати всі замовлення");
            Console.WriteLine("2 — додати замовлення");
            Console.WriteLine("3 — знайти за умовою");
            Console.WriteLine("4 — змінити замовлення");
            Console.WriteLine("5 — видалити замовлення");
            Console.WriteLine("6 — підсумки");
            Console.WriteLine("7 — заповнити тестовими даними");
            Console.WriteLine("8 — довідка");
            Console.WriteLine("9 — вартість доставки залежно від відстані");
            Console.WriteLine("10 — доставки кур'єрів за тиждень");
            Console.WriteLine("0 — вихід");
            Console.Write("Ваш вибір: ");
        }

        // Пауза, щоб результат не зникав одразу після дії
        static void Pause()
        {
            Console.WriteLine("\nНатисніть будь-яку клавішу...");
            Console.ReadKey(true);
            Console.Clear();
        }

        // Пункт 1: довідка про тему проєкту
        static void ShowAbout()
        {
            Console.WriteLine("Тема проєкту: №20 — Доставка їжі.");
            Console.WriteLine("Сутності: Користувач, Замовлення, Статус (довідник).");
            Console.WriteLine("Головна сутність: Замовлення. Полів: 9.");
            Console.WriteLine();
            Console.WriteLine("Поля сутності «Замовлення»:");
            Console.WriteLine("  int    — номер");
            Console.WriteLine("  string — клієнт");
            Console.WriteLine("  string — адреса");
            Console.WriteLine("  string — склад замовлення");
            Console.WriteLine("  double — сума");
            Console.WriteLine("  string — кур'єр");
            Console.WriteLine("  string — час прийняття");
            Console.WriteLine("  string — час доставки");
            Console.WriteLine("  int    — код статусу (значення з довідника «Статус»)");
            Console.WriteLine();
            Console.WriteLine("Підсумкова величина: середній час доставки по кожному кур'єру.");
        }

        // Пункт 2: питає межі й крок, потім друкує таблицю вартості доставки
        static void ShowCostTable()
        {
            Console.WriteLine("Вартість доставки залежно від відстані");
            Console.WriteLine("День: 30 грн + 8 грн/км. Ніч: на 25% дорожче.");
            Console.WriteLine();

            double start = ReadDouble("Початок, км (0,1–20): ", 0.1, 20);
            double end = ReadDouble($"Кінець, км ({start:0.###}–20): ", start, 20);
            double step = ReadDouble("Крок, км (0,1–5): ", 0.1, 5);
            Console.WriteLine();

            PrintCostTable(start, end, step);
        }

        // Друкує таблицю вартості для відстаней від start до end з кроком step
        static void PrintCostTable(double start, double end, double step)
        {
            Console.WriteLine("{0,15}{1,15}{2,15}", "Відстань, км", "День, грн", "Ніч, грн");
            Console.WriteLine(new string('-', 45));

            // 1e-9 — запас на похибку дробових чисел, щоб не зникла остання стрічка
            for (double x = start; x <= end + 1e-9; x += step)
            {
                double day = CalculateCost(x, BaseFee, PerKm);
                double night = ApplyNightRate(day, NightRate);
                Console.WriteLine($"{x,15:F2}{day,15:F2}{night,15:F2}");
            }
        }

        // Повертає вартість доставки: плата за виклик плюс ціна за кілометри
        static double CalculateCost(double distanceKm, double baseFee, double perKm)
        {
            return baseFee + perKm * distanceKm;
        }

        // Повертає вартість із нічною націнкою
        static double ApplyNightRate(double cost, double rate)
        {
            return cost * rate;
        }

        // Пункт 3: питає розміри таблиці (повторює запит при помилці), потім друкує її
        static void ShowCouriersTable()
        {
            int rows = ReadInt("Скільки кур'єрів (рядків, 1–20): ", 1, MaxRows);
            int cols = ReadInt("Скільки днів (стовпців, 1–7): ", 1, MaxCols);

            Console.WriteLine();
            Console.WriteLine("Кількість доставлених замовлень за тиждень");
            Console.WriteLine();

            PrintCouriersTable(rows, cols);
        }

        // Друкує всю таблицю: шапку, рядки кур'єрів і рядок підсумків
        static void PrintCouriersTable(int rows, int cols)
        {
            PrintCouriersHeader(cols);

            int grandTotal = 0; // загальний підсумок
            for (int r = 1; r <= rows; r++)
            {
                int rowSum = CalculateRowTotal(r, cols);
                PrintCourierRow(r, cols, rowSum);
                grandTotal += rowSum;
            }

            PrintSeparator(cols);
            PrintTotalsRow(rows, cols, grandTotal);
        }

        // Друкує шапку: назви стовпців і лінію під ними
        static void PrintCouriersHeader(int cols)
        {
            Console.Write("{0,-10}", "Кур'єр");
            for (int c = 0; c < cols; c++)
            {
                Console.Write("{0,6}", Days[c]);
            }
            Console.WriteLine("{0,8}", "Разом");
            PrintSeparator(cols);
        }

        // Друкує один рядок таблиці: кур'єр, його доставки по днях і підсумок
        static void PrintCourierRow(int courier, int cols, int rowSum)
        {
            Console.Write("{0,-10}", "Кур'єр " + courier);
            for (int c = 0; c < cols; c++)
            {
                Console.Write("{0,6}", Deliveries(courier, c));
            }
            Console.WriteLine("{0,8}", rowSum);
        }

        // Друкує рядок підсумків під таблицею
        static void PrintTotalsRow(int rows, int cols, int grandTotal)
        {
            Console.Write("{0,-10}", "Разом");
            for (int c = 0; c < cols; c++)
            {
                Console.Write("{0,6}", CalculateColumnTotal(c, rows));
            }
            Console.WriteLine("{0,8}", grandTotal);
        }

        // Друкує розділювальну лінію потрібної ширини
        static void PrintSeparator(int cols)
        {
            Console.WriteLine(new string('-', 10 + 6 * cols + 8));
        }

        // Повертає суму доставок одного кур'єра за всі дні
        static int CalculateRowTotal(int courier, int cols)
        {
            int sum = 0;
            for (int c = 0; c < cols; c++)
            {
                sum += Deliveries(courier, c);
            }
            return sum;
        }

        // Повертає суму доставок усіх кур'єрів за один день
        static int CalculateColumnTotal(int day, int rows)
        {
            int sum = 0;
            for (int r = 1; r <= rows; r++)
            {
                sum += Deliveries(r, day);
            }
            return sum;
        }

        // Умовна кількість доставок кур'єра r у день c (навчальні дані: від 2 до 10)
        static int Deliveries(int r, int c)
        {
            return (r * 3 + c * 5 + r * c) % 9 + 2;
        }

        // Питає текст завдовжки від 2 до maxLength символів
        static string ReadText(string prompt, int maxLength)
        {
            while (true)
            {
                Console.Write(prompt);
                string input = Console.ReadLine();
                string text = input == null ? "" : input.Trim();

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
                return text;
            }
        }

        // Перевіряє час у форматі ГГ:хх. У normalized повертає його як «ГГ:хх»
        static bool TryParseTime(string text, out string normalized)
        {
            normalized = "";
            if (text == null)
            {
                return false;
            }
            if (!DateTime.TryParseExact(text.Trim(), "H:mm", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out DateTime time))
            {
                return false;
            }
            normalized = time.ToString("HH:mm", CultureInfo.InvariantCulture);
            return true;
        }

        // Питає час, поки користувач не введе його правильно
        static string ReadTime(string prompt)
        {
            while (true)
            {
                Console.Write(prompt);
                if (TryParseTime(Console.ReadLine(), out string time))
                {
                    return time;
                }
                Console.WriteLine("Помилка: потрібен час у форматі ГГ:хх, наприклад 12:45.");
            }
        }

        // Питає час доставки, який не може бути раніше за час прийняття
        static string ReadDeliveryTime(string accepted)
        {
            while (true)
            {
                string delivered = ReadTime("Час доставки (ГГ:хх): ");
                if (ToMinutes(delivered) >= ToMinutes(accepted))
                {
                    return delivered;
                }
                Console.WriteLine("Помилка: час доставки не може бути раніше за час прийняття.");
            }
        }

        // Переводить «ГГ:хх» у хвилини від початку доби
        static int ToMinutes(string time)
        {
            int hours = int.Parse(time.Substring(0, 2));
            int minutes = int.Parse(time.Substring(3, 2));
            return hours * 60 + minutes;
        }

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
            count++;   // лічильники збільшуємо лише після присвоєнь
            nextId++;
            return true;
        }

        // Додає замовлення: спершу збирає всі поля в локальні змінні, потім записує в масиви
        static void AddOrder()
        {
            if (count == Capacity)
            {
                Console.WriteLine("Сховище заповнене, видаліть щось зайве.");
                return;
            }

            string client = ReadText("Клієнт: ", MaxClient);
            string address = ReadText("Адреса: ", MaxAddress);
            string item = ReadText("Склад замовлення: ", MaxItem);
            double amount = ReadDouble("Сума, грн (0–99999): ", 0, 99999);
            string courier = ReadText("Кур'єр: ", MaxCourier);
            string accepted = ReadTime("Час прийняття (ГГ:хх): ");
            string delivered = ReadDeliveryTime(accepted);
            int status = ReadInt("Код статусу (1–4): ", 1, 4);

            StoreOrder(client, address, item, amount, courier, accepted, delivered, status);
            Console.WriteLine($"Додано замовлення №{ids[count - 1]}.");
        }

        // Друкує шапку таблиці замовлень
        static void PrintTableHeader()
        {
            Console.WriteLine("{0,-4}{1,-14}{2,-18}{3,-20}{4,9} {5,-10}{6,7}{7,9}{8,7}",
                "№", "Клієнт", "Адреса", "Склад", "Сума", "Кур'єр", "Прийом", "Доставка", "Статус");
            Console.WriteLine(new string('-', 99));
        }

        // Друкує один рядок таблиці — замовлення з індексом i
        static void PrintOrderRow(int i)
        {
            Console.WriteLine("{0,-4}{1,-14}{2,-18}{3,-20}{4,9:F2} {5,-10}{6,7}{7,9}{8,7}",
                ids[i], clients[i], addresses[i], items[i], amounts[i],
                couriers[i], acceptedAt[i], deliveredAt[i], statusIds[i]);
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
            for (int i = 0; i < count; i++) // до count, а не до ids.Length
            {
                PrintOrderRow(i);
            }
            Console.WriteLine($"\nЗамовлень: {count}.");
            Console.WriteLine();
            PrintCourierAverages();
        }

        // Заповнює сховище шістьма готовими замовленнями без запитань
        static void FillDemoData()
        {
            string[] dClients = { "Олена Мельник", "Ігор Коваль", "Наталія Бойко", "Петро Шевчук", "Оксана Лис", "Тарас Гнатюк" };
            string[] dAddresses = { "вул. Шевченка, 12", "просп. Миру, 5", "Лесі Українки, 8", "Грушевського, 3", "пров. Тихий, 7", "вул. Садова, 21" };
            string[] dItems = { "Піца Маргарита", "Суші-сет, кола", "Борщ, пампушки", "Бургер, фрі", "Салат Цезар", "Вареники, сметана" };
            double[] dAmounts = { 285.00, 540.50, 210.00, 320.00, 175.00, 195.50 };
            string[] dCouriers = { "Андрій", "Марія", "Андрій", "Марія", "Дмитро", "Дмитро" };
            string[] dAccepted = { "12:10", "12:30", "13:05", "13:20", "13:40", "14:00" };
            string[] dDelivered = { "12:45", "13:15", "13:40", "13:50", "14:05", "14:40" };
            int[] dStatuses = { 4, 4, 3, 3, 2, 1 };

            int added = 0;
            for (int i = 0; i < dClients.Length; i++)
            {
                if (!StoreOrder(dClients[i], dAddresses[i], dItems[i], dAmounts[i],
                        dCouriers[i], dAccepted[i], dDelivered[i], dStatuses[i]))
                {
                    Console.WriteLine("Сховище заповнене.");
                    break;
                }
                added++;
            }
            Console.WriteLine($"Додано тестових замовлень: {added}.");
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

        // Перевіряє, що значення з індексом index зустрілося вперше
        static bool IsFirstOccurrence(string[] values, int index)
        {
            for (int j = 0; j < index; j++)
            {
                if (values[j] == values[index])
                {
                    return false;
                }
            }
            return true;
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
                    Console.WriteLine("  {0,-10}{1,6:F1} хв", couriers[i], average);
                }
            }
        }

        // Лінійний пошук: повертає індекс запису з номером id або -1, якщо такого немає
        static int FindIndexById(int[] ids, int count, int id)
        {
            for (int i = 0; i < count; i++)
            {
                if (ids[i] == id)
                {
                    return i; // знайшли — виходимо одразу
                }
            }
            return -1; // дійшли до кінця, нічого немає
        }

        // Пункт «знайти»: обирає, за яким полем шукати
        static void FindOrders()
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            Console.WriteLine("1 — за частиною імені клієнта");
            Console.WriteLine("2 — за діапазоном суми");
            int mode = ReadInt("Ваш вибір: ", 1, 2);
            Console.WriteLine();

            if (mode == 1)
            {
                SearchByClient();
            }
            else
            {
                SearchBySumRange();
            }
        }

        // Шукає за входженням тексту в ім'я клієнта (поки що з урахуванням регістру)
        static void SearchByClient()
        {
            string query = ReadText("Частина імені клієнта: ", MaxClient);
            Console.WriteLine();

            int found = 0;
            for (int i = 0; i < count; i++)
            {
                if (clients[i].Contains(query))
                {
                    if (found == 0)
                    {
                        PrintTableHeader(); // шапка лише тоді, коли є що показувати
                    }
                    PrintOrderRow(i);
                    found++;
                }
            }

            if (found == 0)
            {
                Console.WriteLine("Нічого не знайдено.");
            }
            else
            {
                Console.WriteLine($"\nЗнайдено: {found}.");
            }
        }

        // Шукає замовлення, сума яких потрапляє в проміжок від low до high
        static void SearchBySumRange()
        {
            double low = ReadDouble("Сума від, грн (0–99999): ", 0, 99999);
            double high = ReadDouble("Сума до, грн (0–99999): ", 0, 99999);
            if (low > high)
            {
                Console.WriteLine("Помилка: нижня межа більша за верхню.");
                return;
            }
            Console.WriteLine();

            int found = 0;
            for (int i = 0; i < count; i++)
            {
                if (amounts[i] >= low && amounts[i] <= high)
                {
                    if (found == 0)
                    {
                        PrintTableHeader();
                    }
                    PrintOrderRow(i);
                    found++;
                }
            }

            if (found == 0)
            {
                Console.WriteLine("У цьому проміжку замовлень немає.");
            }
            else
            {
                Console.WriteLine($"\nЗнайдено: {found}.");
            }
        }

        // Пункт «змінити»: порожній Enter лишає поле без змін, номер не редагується
        static void EditOrder()
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            int id = ReadInt("Номер замовлення: ", 1, MaxId);
            int index = FindIndexById(ids, count, id);
            if (index == -1)
            {
                Console.WriteLine($"Замовлення №{id} немає.");
                return;
            }

            Console.WriteLine("Порожній Enter лишає значення без змін.");
            string client = EditText("Клієнт", clients[index], MaxClient);
            string address = EditText("Адреса", addresses[index], MaxAddress);
            string item = EditText("Склад замовлення", items[index], MaxItem);
            double amount = EditDouble("Сума, грн", amounts[index], 0, 99999);
            string courier = EditText("Кур'єр", couriers[index], MaxCourier);
            string accepted = EditTime("Час прийняття", acceptedAt[index]);
            string delivered = EditTime("Час доставки", deliveredAt[index]);
            int status = EditInt("Код статусу (1–4)", statusIds[index], 1, 4);

            // Перевіряємо пару часів уже після введення, і записуємо лише коли все гаразд
            if (ToMinutes(delivered) < ToMinutes(accepted))
            {
                Console.WriteLine("Помилка: час доставки раніше за час прийняття. Зміни не збережено.");
                return;
            }

            clients[index] = client;
            addresses[index] = address;
            items[index] = item;
            amounts[index] = amount;
            couriers[index] = courier;
            acceptedAt[index] = accepted;
            deliveredAt[index] = delivered;
            statusIds[index] = status;
            Console.WriteLine($"Замовлення №{id} змінено.");
        }

        // Питає новий текст; порожній Enter повертає поточне значення
        static string EditText(string label, string current, int maxLength)
        {
            while (true)
            {
                Console.Write($"{label} [{current}]: ");
                string input = Console.ReadLine();
                string text = input == null ? "" : input.Trim();

                if (text.Length == 0)
                {
                    return current;
                }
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
                return text;
            }
        }

        // Питає нове дробове число; порожній Enter повертає поточне значення
        static double EditDouble(string label, double current, double min, double max)
        {
            while (true)
            {
                Console.Write($"{label} [{current:F2}]: ");
                string input = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input))
                {
                    return current;
                }
                if (double.TryParse(NormalizeNumber(input), NumberStyles.Float,
                        CultureInfo.InvariantCulture, out double value) && value >= min && value <= max)
                {
                    return value;
                }
                Console.WriteLine($"Помилка: потрібне число від {min:0.###} до {max:0.###}.");
            }
        }

        // Питає новий час; порожній Enter повертає поточне значення
        static string EditTime(string label, string current)
        {
            while (true)
            {
                Console.Write($"{label} [{current}]: ");
                string input = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input))
                {
                    return current;
                }
                if (TryParseTime(input, out string time))
                {
                    return time;
                }
                Console.WriteLine("Помилка: потрібен час у форматі ГГ:хх, наприклад 12:45.");
            }
        }

        // Питає нове ціле число; порожній Enter повертає поточне значення
        static int EditInt(string label, int current, int min, int max)
        {
            while (true)
            {
                Console.Write($"{label} [{current}]: ");
                string input = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input))
                {
                    return current;
                }
                if (int.TryParse(input, out int value) && value >= min && value <= max)
                {
                    return value;
                }
                Console.WriteLine($"Помилка: потрібне ціле число від {min} до {max}.");
            }
        }

        // Пункт «видалити»: три перевірки, зсув усіх масивів і зменшення лічильника
        static void DeleteOrder()
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє.");
                return;
            }

            int id = ReadInt("Номер замовлення: ", 1, MaxId);
            int index = FindIndexById(ids, count, id);
            if (index == -1)
            {
                Console.WriteLine($"Замовлення №{id} немає.");
                return;
            }

            Console.Write($"Видалити замовлення №{id} ({clients[index]})? (так/ні): ");
            string answer = Console.ReadLine();
            if (answer == null || answer.Trim().ToLower() != "так")
            {
                Console.WriteLine("Скасовано.");
                return;
            }

            // Усе, що після видаленого, зсуваємо вліво. Цикл — до count - 1, усі 9 масивів разом
            for (int i = index; i < count - 1; i++)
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
            Console.WriteLine($"Замовлення №{id} видалено. Лишилося замовлень: {count}.");
        }

        // Пункт «підсумки»: усе рахує CalculateSummary, цей метод лише виводить
        static void ShowSummary()
        {
            if (count == 0)
            {
                Console.WriteLine("Сховище порожнє: підсумків немає.");
                return;
            }

            CalculateSummary(out int total, out double minAmount, out int minId,
                out double maxAmount, out int maxId, out double averageAmount,
                out string[] courierNames, out double[] courierAverages, out int courierKinds);

            Console.WriteLine($"Замовлень: {total}");
            Console.WriteLine($"Найбільша сума: {maxAmount:F2} грн (замовлення №{maxId})");
            Console.WriteLine($"Найменша сума: {minAmount:F2} грн (замовлення №{minId})");
            Console.WriteLine($"Середня сума: {averageAmount:F2} грн");
            Console.WriteLine();
            Console.WriteLine("Середній час доставки по кур'єрах:");
            for (int k = 0; k < courierKinds; k++)
            {
                Console.WriteLine("  {0,-10}{1,6:F1} хв", courierNames[k], courierAverages[k]);
            }
        }

        // Рахує всі підсумки за один прохід по замовленнях. Кожна величина — через out
        static void CalculateSummary(out int total, out double minAmount, out int minId,
            out double maxAmount, out int maxId, out double averageAmount,
            out string[] courierNames, out double[] courierAverages, out int courierKinds)
        {
            // Спершу присвоюємо всім out-параметрам початкові значення
            total = count;
            minAmount = 0;
            minId = 0;
            maxAmount = 0;
            maxId = 0;
            averageAmount = 0;
            courierNames = new string[Capacity];
            courierAverages = new double[Capacity];
            courierKinds = 0;
            if (count == 0)
            {
                return; // для порожнього сховища ділити нема на що
            }

            double[] minutesSum = new double[Capacity]; // сума хвилин доставки по кур'єру
            int[] deliveries = new int[Capacity];       // кількість замовлень кур'єра
            double amountSum = 0;

            // Максимум і мінімум починаємо з першого елемента, а не з нуля
            minAmount = amounts[0];
            minId = ids[0];
            maxAmount = amounts[0];
            maxId = ids[0];

            for (int i = 0; i < count; i++)
            {
                amountSum += amounts[i];
                if (amounts[i] > maxAmount)
                {
                    maxAmount = amounts[i];
                    maxId = ids[i];
                }
                if (amounts[i] < minAmount)
                {
                    minAmount = amounts[i];
                    minId = ids[i];
                }

                int k = FindCourier(courierNames, courierKinds, couriers[i]);
                if (k == -1) // перший раз бачимо цього кур'єра
                {
                    k = courierKinds;
                    courierNames[k] = couriers[i];
                    courierKinds++;
                }
                minutesSum[k] += ToMinutes(deliveredAt[i]) - ToMinutes(acceptedAt[i]);
                deliveries[k]++;
            }

            averageAmount = amountSum / count;
            for (int j = 0; j < courierKinds; j++)
            {
                courierAverages[j] = minutesSum[j] / deliveries[j];
            }
        }

        // Шукає кур'єра серед перших kinds імен; повертає індекс або -1
        static int FindCourier(string[] names, int kinds, string name)
        {
            for (int i = 0; i < kinds; i++)
            {
                if (names[i] == name)
                {
                    return i;
                }
            }
            return -1;
        }

        // Питає ціле число від min до max, поки користувач не введе прийнятне
        static int ReadInt(string prompt, int min, int max)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = Console.ReadLine();

                if (!int.TryParse(text, out int value))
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

        // Питає дробове число від min до max, поки користувач не введе прийнятне.
        // Крапка й кома як роздільник сприймаються однаково
        static double ReadDouble(string prompt, double min, double max)
        {
            while (true)
            {
                Console.Write(prompt);
                string text = NormalizeNumber(Console.ReadLine());

                if (!double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
                {
                    Console.WriteLine("Помилка: потрібно ввести число, наприклад 2,5.");
                    continue;
                }
                // Запис «не (в межах)» відсіює й NaN, який порівняннями не ловиться
                if (!(value >= min && value <= max))
                {
                    Console.WriteLine($"Помилка: число має бути від {min:0.###} до {max:0.###}.");
                    continue;
                }
                return value;
            }
        }

        // Готує текст до розбору: прибирає пробіли, кому міняє на крапку
        static string NormalizeNumber(string text)
        {
            if (text == null)
            {
                return "";
            }
            return text.Trim().Replace(',', '.');
        }
    }
}
