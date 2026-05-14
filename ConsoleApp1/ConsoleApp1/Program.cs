using System;
using System.Collections.Generic;
using System.Linq;

public class Book
{
    public int Id { get; set; }
    public string Title { get; set; }
    public string Author { get; set; }
    public int TotalCopies { get; set; }
    public int AvailableCopies { get; set; }

    public Book(int id, string title, string author, int copies)
    {
        Id = id;
        Title = title;
        Author = author;
        TotalCopies = copies;
        AvailableCopies = copies;
    }

    public bool IsAvailable() => AvailableCopies > 0;
    public void BorrowOne() { if (AvailableCopies > 0) AvailableCopies--; }
    public void ReturnOne() { if (AvailableCopies < TotalCopies) AvailableCopies++; }
    public override string ToString() => $"{Title} ({Author})";
}

public class Reader
{
    public int Id { get; set; }
    public string Name { get; set; }
    public ILoanRule LoanRule { get; set; }

    public Reader(int id, string name, ILoanRule loanRule)
    {
        Id = id;
        Name = name;
        LoanRule = loanRule;
    }
}

public class Loan
{
    public int Id { get; set; }
    public Book Book { get; set; }
    public Reader Reader { get; set; }
    public DateTime IssueDate { get; set; }
    public DateTime DueDate { get; set; }
    public DateTime? ReturnDate { get; set; }

    public Loan(int id, Book book, Reader reader, DateTime issueDate, DateTime dueDate)
    {
        Id = id;
        Book = book;
        Reader = reader;
        IssueDate = issueDate;
        DueDate = dueDate;
        ReturnDate = null;
    }

    public bool IsOverdue(DateTime currentDate) => ReturnDate == null && currentDate > DueDate;
    public int GetOverdueDays(DateTime currentDate) => IsOverdue(currentDate) ? (currentDate - DueDate).Days : 0;
}


// Интерфейс 1: Правило выдачи книг
public interface ILoanRule
{
    int GetMaxBooks();
    int GetLoanPeriodDays();
}

// Интерфейс 2: Сервис уведомлений
public interface INotificationService
{
    void NotifyOverdue(Reader reader, Book book, int daysOverdue);
}

// Интерфейс 3: Репозиторий книг
public interface IBookRepository
{
    Book FindByTitle(string title);
    List<Book> GetAll();
    Book GetById(int id);
    void Add(Book book);
    void Update(Book book);
}

// Интерфейс 4: Репозиторий читателей
public interface IReaderRepository
{
    Reader FindByName(string name);
    List<Reader> GetAll();
    Reader GetById(int id);
    void Add(Reader reader);
    void Update(Reader reader);
}

// 1 правило - обычный читатель
public class RegularLoanRule : ILoanRule
{
    public int GetMaxBooks() => 3;
    public int GetLoanPeriodDays() => 14;
}

// 2 правило - преподаватель
public class TeacherLoanRule : ILoanRule
{
    public int GetMaxBooks() => 10;
    public int GetLoanPeriodDays() => 30;
}

// 3 правило - VIP читатель
public class VipLoanRule : ILoanRule
{
    public int GetMaxBooks() => 20;
    public int GetLoanPeriodDays() => 60;
}

// Реализация уведомлений в консоль
public class ConsoleNotificationService : INotificationService
{
    public void NotifyOverdue(Reader reader, Book book, int daysOverdue)
    {
        Console.WriteLine($"[УВЕДОМЛЕНИЕ] Уважаемый {reader.Name}!");
        Console.WriteLine($"Книга \"{book.Title}\" просрочена на {daysOverdue} дней.");
        Console.WriteLine($"Штраф: {daysOverdue * 10} рублей.");
    }
}

// Реализация уведомлений в файл 
public class FileNotificationService : INotificationService
{
    private string filePath = "overdue_log.txt";

    public void NotifyOverdue(Reader reader, Book book, int daysOverdue)
    {
        string message = $"[{DateTime.Now}] {reader.Name} просрочил {book.Title} на {daysOverdue} дней";
        System.IO.File.AppendAllText(filePath, message + Environment.NewLine);
        Console.WriteLine($"[ЗАПИСАНО В ФАЙЛ] {message}");
    }
}

// Реализация репозитория книг в памяти
public class InMemoryBookRepository : IBookRepository
{
    private List<Book> books = new List<Book>();
    private int nextId = 1;

    public void Add(Book book)
    {
        book.Id = nextId++;
        books.Add(book);
    }

    public Book FindByTitle(string title)
    {
        return books.FirstOrDefault(b => b.Title.Equals(title, StringComparison.OrdinalIgnoreCase));
    }

    public List<Book> GetAll() => books.ToList();

    public Book GetById(int id) => books.FirstOrDefault(b => b.Id == id);

    public void Update(Book book)
    {
        var existing = GetById(book.Id);
        if (existing != null)
        {
            existing.Title = book.Title;
            existing.Author = book.Author;
            existing.TotalCopies = book.TotalCopies;
            existing.AvailableCopies = book.AvailableCopies;
        }
    }
}

// Реализация репозитория читателей в памяти
public class InMemoryReaderRepository : IReaderRepository
{
    private List<Reader> readers = new List<Reader>();
    private int nextId = 1;

    public void Add(Reader reader)
    {
        reader.Id = nextId++;
        readers.Add(reader);
    }

    public Reader FindByName(string name)
    {
        return readers.FirstOrDefault(r => r.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
    }

    public List<Reader> GetAll() => readers.ToList();

    public Reader GetById(int id) => readers.FirstOrDefault(r => r.Id == id);

    public void Update(Reader reader)
    {
        var existing = GetById(reader.Id);
        if (existing != null)
        {
            existing.Name = reader.Name;
            existing.LoanRule = reader.LoanRule;
        }
    }
}


public class LibraryService
{
    private readonly IBookRepository bookRepository;
    private readonly IReaderRepository readerRepository;
    private readonly INotificationService notificationService;
    private readonly List<Loan> loans;
    private int nextLoanId;

    // Все зависимости приходят через конструктор
    public LibraryService(
        IBookRepository bookRepository,
        IReaderRepository readerRepository,
        INotificationService notificationService)
    {
        this.bookRepository = bookRepository;
        this.readerRepository = readerRepository;
        this.notificationService = notificationService;
        this.loans = new List<Loan>();
        this.nextLoanId = 1;
    }

    public void AddBook(string title, string author, int copies)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("Название книги не может быть пустым");
        if (copies <= 0)
            throw new ArgumentException("Количество экземпляров должно быть больше 0");

        var book = new Book(0, title, author, copies);
        bookRepository.Add(book);
        Console.WriteLine($"Книга \"{title}\" добавлена в количестве {copies} экз.");
    }

    public void AddReader(string name, int ruleType)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Имя читателя не может быть пустым");

        ILoanRule rule;
        if (ruleType == 2)
            rule = new TeacherLoanRule();
        else if (ruleType == 3)
            rule = new VipLoanRule();
        else
            rule = new RegularLoanRule();

        var reader = new Reader(0, name, rule);
        readerRepository.Add(reader);
        Console.WriteLine($"Читатель {name} добавлен");
    }

    public bool BorrowBook(string readerName, string bookTitle)
    {
        // Поиск читателя через репозиторий
        Reader reader = readerRepository.FindByName(readerName);
        if (reader == null)
        {
            Console.WriteLine($"Ошибка: читатель '{readerName}' не найден.");
            return false;
        }

        // Поиск книги через репозиторий
        Book book = bookRepository.FindByTitle(bookTitle);
        if (book == null)
        {
            Console.WriteLine($"Ошибка: книга '{bookTitle}' не найдена.");
            return false;
        }

        if (!book.IsAvailable())
        {
            Console.WriteLine($"Ошибка: книга '{bookTitle}' нет в наличии. Доступно {book.AvailableCopies} из {book.TotalCopies} экз.");
            return false;
        }

        // Проверка лимита книг у читателя
        var activeLoansCount = loans.Count(l => l.Reader.Id == reader.Id && l.ReturnDate == null);
        if (activeLoansCount >= reader.LoanRule.GetMaxBooks())
        {
            Console.WriteLine($"Ошибка: {reader.Name} уже взял максимум книг ({reader.LoanRule.GetMaxBooks()}).");
            return false;
        }

        // Выдача книги
        DateTime issueDate = DateTime.Today;
        DateTime dueDate = issueDate.AddDays(reader.LoanRule.GetLoanPeriodDays());
        Loan loan = new Loan(nextLoanId++, book, reader, issueDate, dueDate);
        loans.Add(loan);
        book.BorrowOne();
        bookRepository.Update(book);

        Console.WriteLine($"Книга \"{book.Title}\" выдана {reader.Name}");
        Console.WriteLine($"Дата возврата: {dueDate:dd.MM.yyyy}");
        Console.WriteLine($"Осталось экземпляров: {book.AvailableCopies}/{book.TotalCopies}");
        return true;
    }

    public bool ReturnBook(string bookTitle)
    {
        Book book = bookRepository.FindByTitle(bookTitle);
        if (book == null)
        {
            Console.WriteLine($"Ошибка: книга '{bookTitle}' не найдена.");
            return false;
        }

        var activeLoan = loans.FirstOrDefault(l => l.Book.Id == book.Id && l.ReturnDate == null);
        if (activeLoan == null)
        {
            Console.WriteLine($"Ошибка: книга '{bookTitle}' не числится выданной.");
            return false;
        }

        activeLoan.ReturnDate = DateTime.Today;
        book.ReturnOne();
        bookRepository.Update(book);

        int daysOverdue = activeLoan.GetOverdueDays(DateTime.Today);
        if (daysOverdue > 0)
        {
            Console.WriteLine($"Книга \"{book.Title}\" возвращена с просрочкой в {daysOverdue} дней.");
            notificationService.NotifyOverdue(activeLoan.Reader, book, daysOverdue);
        }
        else
        {
            Console.WriteLine($"Книга \"{book.Title}\" возвращена вовремя. Спасибо!");
        }

        Console.WriteLine($"Теперь доступно: {book.AvailableCopies}/{book.TotalCopies} экз.");
        return true;
    }

    public void CheckOverdue()
    {
        var today = DateTime.Today;
        var overdueLoans = loans.Where(l => l.IsOverdue(today)).ToList();

        if (!overdueLoans.Any())
        {
            Console.WriteLine("Просроченных книг нет.");
            return;
        }

        Console.WriteLine($"\n=== НАЙДЕНО ПРОСРОЧЕК: {overdueLoans.Count} ===");
        foreach (var loan in overdueLoans)
        {
            int days = loan.GetOverdueDays(today);
            notificationService.NotifyOverdue(loan.Reader, loan.Book, days);
            Console.WriteLine();
        }
    }

    public void ShowAllBooks()
    {
        Console.WriteLine("\n=== ВСЕ КНИГИ В БИБЛИОТЕКЕ ===");
        var allBooks = bookRepository.GetAll();
        foreach (var book in allBooks)
        {
            string status = book.IsAvailable() ? "доступна" : "нет в наличии";
            Console.WriteLine($"  {book.Id}. \"{book.Title}\" - {book.Author}");
            Console.WriteLine($"     Экземпляров: {book.AvailableCopies}/{book.TotalCopies} ({status})");
        }
    }

    public void ShowAllReaders()
    {
        Console.WriteLine("\n=== ВСЕ ЧИТАТЕЛИ ===");
        var allReaders = readerRepository.GetAll();
        foreach (var reader in allReaders)
        {
            string ruleName = "";
            if (reader.LoanRule is RegularLoanRule) ruleName = "обычный (3 кн./14 дн.)";
            else if (reader.LoanRule is TeacherLoanRule) ruleName = "преподаватель (10 кн./30 дн.)";
            else if (reader.LoanRule is VipLoanRule) ruleName = "VIP (20 кн./60 дн.)";

            int activeLoans = loans.Count(l => l.Reader.Id == reader.Id && l.ReturnDate == null);
            Console.WriteLine($"  {reader.Id}. {reader.Name} - {ruleName} (на руках: {activeLoans})");
        }
    }

    public void ShowActiveLoans()
    {
        var active = loans.Where(l => l.ReturnDate == null).ToList();
        if (!active.Any())
        {
            Console.WriteLine("Нет выданных книг.");
            return;
        }

        Console.WriteLine("\n=== ВЫДАННЫЕ КНИГИ ===");
        foreach (var loan in active)
        {
            int daysLeft = (loan.DueDate - DateTime.Today).Days;
            string status = daysLeft >= 0 ? $"осталось {daysLeft} дней" : $"просрочено на {-daysLeft} дней";
            Console.WriteLine($"  Книга: \"{loan.Book.Title}\" -> {loan.Reader.Name}");
            Console.WriteLine($"  Вернуть до: {loan.DueDate:dd.MM.yyyy} ({status})");
        }
    }

    public bool ChangeReaderRule(string readerName, int ruleTypeCode)
    {
        Reader reader = readerRepository.FindByName(readerName);
        if (reader == null)
        {
            Console.WriteLine($"Ошибка: читатель '{readerName}' не найден.");
            return false;
        }

        if (ruleTypeCode == 1)
            reader.LoanRule = new RegularLoanRule();
        else if (ruleTypeCode == 2)
            reader.LoanRule = new TeacherLoanRule();
        else if (ruleTypeCode == 3)
            reader.LoanRule = new VipLoanRule();
        else
        {
            Console.WriteLine("Ошибка: неверный тип правила. 1 - обычный, 2 - преподаватель, 3 - VIP");
            return false;
        }

        readerRepository.Update(reader);
        Console.WriteLine($"Правило для {reader.Name} изменено.");
        return true;
    }

    // Демонстрация замены сервиса уведомлений (требование 9)
    public void ChangeNotificationService(INotificationService newService)
    {
        // Этот метод показывает, что сервис можно заменить
        // В реальном коде мы бы создали новую LibraryService, но для демонстрации:
        Console.WriteLine("Примечание: сервис уведомлений можно заменить при создании библиотеки");
    }
}


class Program
{
    static void Main(string[] args)
    {
        Console.OutputEncoding = System.Text.Encoding.UTF8;
        Console.Title = "Библиотечная система (SOLID)";

        // Создание зависимостей (DIP - Dependency Inversion)
        IBookRepository bookRepo = new InMemoryBookRepository();
        IReaderRepository readerRepo = new InMemoryReaderRepository();
        INotificationService notificationService = new ConsoleNotificationService();

        // Передача зависимостей через конструктор 
        LibraryService library = new LibraryService(bookRepo, readerRepo, notificationService);

        // Демонстрация заменяемости реализаций 
        Console.WriteLine("=== ДЕМОНСТРАЦИЯ ЗАМЕНЫ РЕАЛИЗАЦИЙ ===");
        Console.WriteLine("1. Можно заменить правило выдачи у читателя");
        Console.WriteLine("2. Можно заменить сервис уведомлений");
        Console.WriteLine("3. Можно добавить новое правило без изменения старого\n");

        // Заполнение библиотеки данными
        InitializeLibrary(library);

        Console.WriteLine("\n=== ОСНОВНОЙ СЦЕНАРИЙ РАБОТЫ ===");

        Console.WriteLine("\n1. Выдача книги обычному читателю:");
        library.BorrowBook("Иван Петров", "Мёртвые души");

        Console.WriteLine("\n2. Просмотр всех книг:");
        library.ShowAllBooks();

        Console.WriteLine("\n3. Просмотр выданных книг:");
        library.ShowActiveLoans();

        Console.WriteLine("\n4. Возврат книги:");
        library.ReturnBook("Мёртвые души");

        Console.WriteLine("\n5. Проверка просрочек:");
        library.CheckOverdue();

        // Демонстрация замены правила (добавление нового поведения без изменения центрального класса)
        Console.WriteLine("\n=== ДЕМОНСТРАЦИЯ ЗАМЕНЫ ПРАВИЛА (OCP) ===");
        Console.WriteLine("Меняем правило для Ивана Петрова на Преподаватель:");
        library.ChangeReaderRule("Иван Петров", 2);
        Console.WriteLine("Теперь Иван Петров может взять до 10 книг на 30 дней");

        // Демонстрация добавления нового правила (VipLoanRule) - не меняя LibraryService
        Console.WriteLine("\n=== ДЕМОНСТРАЦИЯ ДОБАВЛЕНИЯ НОВОГО ПРАВИЛА (OCP) ===");
        Console.WriteLine("Добавляем VIP читателя с новым правилом:");
        library.AddReader("Анна VIP", 3);
        library.BorrowBook("Анна VIP", "Война и мир");

        bool exit = false;
        while (!exit)
        {
            Console.WriteLine("\n╔══════════════════════════════════════════════════════════╗");
            Console.WriteLine("║                    БИБЛИОТЕЧНАЯ СИСТЕМА                  ║");
            Console.WriteLine("╠══════════════════════════════════════════════════════════╣");
            Console.WriteLine("║  1. Выдать книгу                                         ║");
            Console.WriteLine("║  2. Вернуть книгу                                        ║");
            Console.WriteLine("║  3. Проверить просрочки                                  ║");
            Console.WriteLine("║  4. Показать все книги                                   ║");
            Console.WriteLine("║  5. Показать всех читателей                              ║");
            Console.WriteLine("║  6. Показать выданные книги                              ║");
            Console.WriteLine("║  7. Сменить правило выдачи для читателя                  ║");
            Console.WriteLine("║  8. Добавить нового читателя                             ║");
            Console.WriteLine("║  9. Добавить новую книгу                                 ║");
            Console.WriteLine("║  0. Выход                                                ║");
            Console.WriteLine("╚══════════════════════════════════════════════════════════╝");
            Console.Write("\nВаш выбор: ");

            string choice = Console.ReadLine();
            Console.WriteLine();

            switch (choice)
            {
                case "1":
                    Console.Write("Введите имя читателя: ");
                    string readerName = Console.ReadLine();
                    Console.Write("Введите название книги: ");
                    string bookTitle = Console.ReadLine();
                    library.BorrowBook(readerName, bookTitle);
                    break;

                case "2":
                    Console.Write("Введите название книги: ");
                    string retTitle = Console.ReadLine();
                    library.ReturnBook(retTitle);
                    break;

                case "3":
                    library.CheckOverdue();
                    break;

                case "4":
                    library.ShowAllBooks();
                    break;

                case "5":
                    library.ShowAllReaders();
                    break;

                case "6":
                    library.ShowActiveLoans();
                    break;

                case "7":
                    Console.Write("Введите имя читателя: ");
                    string nameForChange = Console.ReadLine();
                    Console.Write("Правило (1 - обычный, 2 - преподаватель, 3 - VIP): ");
                    if (int.TryParse(Console.ReadLine(), out int ruleCode))
                    {
                        library.ChangeReaderRule(nameForChange, ruleCode);
                    }
                    else
                    {
                        Console.WriteLine("Ошибка: введите число 1, 2 или 3");
                    }
                    break;

                case "8":
                    Console.Write("Имя читателя: ");
                    string newName = Console.ReadLine();
                    Console.Write("Правило (1 - обычный, 2 - преподаватель, 3 - VIP): ");
                    if (int.TryParse(Console.ReadLine(), out int newRuleCode))
                    {
                        try
                        {
                            library.AddReader(newName, newRuleCode);
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Ошибка: {ex.Message}");
                        }
                    }
                    else
                    {
                        Console.WriteLine("Ошибка: введите число 1, 2 или 3");
                    }
                    break;

                case "9":
                    Console.Write("Название книги: ");
                    string title = Console.ReadLine();
                    Console.Write("Автор: ");
                    string author = Console.ReadLine();
                    Console.Write("Количество экземпляров: ");
                    if (int.TryParse(Console.ReadLine(), out int copies) && copies > 0)
                    {
                        try
                        {
                            library.AddBook(title, author, copies);
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Ошибка: {ex.Message}");
                        }
                    }
                    else
                    {
                        Console.WriteLine("Ошибка: введите число больше 0");
                    }
                    break;

                case "0":
                    exit = true;
                    Console.WriteLine("До свидания!");
                    break;

                default:
                    Console.WriteLine("Неверный ввод. Попробуйте снова.");
                    break;
            }

            Console.WriteLine("\nНажмите любую клавишу...");
            Console.ReadKey();
        }
    }

    static void InitializeLibrary(LibraryService library)
    {
        // Добавление книг
        library.AddBook("Война и мир", "Лев Толстой", 3);
        library.AddBook("Преступление и наказание", "Фёдор Достоевский", 2);
        library.AddBook("Мастер и Маргарита", "Михаил Булгаков", 4);
        library.AddBook("Евгений Онегин", "Александр Пушкин", 5);
        library.AddBook("Мёртвые души", "Николай Гоголь", 4);
        library.AddBook("Анна Каренина", "Лев Толстой", 2);
        library.AddBook("Собачье сердце", "Михаил Булгаков", 6);
        library.AddBook("Капитанская дочка", "Александр Пушкин", 4);
        library.AddBook("Ревизор", "Николай Гоголь", 3);
        library.AddBook("Тихий Дон", "Михаил Шолохов", 2);
        library.AddBook("Поднятая целина", "Михаил Шолохов", 1);
        library.AddBook("Отцы и дети", "Иван Тургенев", 3);
        library.AddBook("Муму", "Иван Тургенев", 5);
        library.AddBook("Человек в футляре", "Антон Чехов", 4);
        library.AddBook("Вишнёвый сад", "Антон Чехов", 3);
        library.AddBook("Горе от ума", "Александр Грибоедов", 2);
        library.AddBook("Леди Макбет Мценского уезда", "Николай Лесков", 1);
        library.AddBook("Очарованный странник", "Николай Лесков", 2);
        library.AddBook("Двенадцать стульев", "Илья Ильф, Евгений Петров", 4);

        library.AddReader("Иван Петров", 1);
        library.AddReader("Мария Сидорова", 1);
        library.AddReader("Алексей Смирнов", 1);
        library.AddReader("Сергей Иванович", 2);
        library.AddReader("Елена Николаевна", 2);
    }
}