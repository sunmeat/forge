namespace Sunmeat.Forge;

public sealed partial class ForgeScenarios
{
    /// <summary>Creates hotel guests, rooms and nonoverlapping historical stays.</summary>
    public ForgeDataset Hotel(int guests = 40, int rooms = 20, int bookings = 100, CancellationToken cancellationToken = default)
    {
        RequireParent(bookings, guests, nameof(guests));
        RequirePairs(bookings, rooms, 30, nameof(bookings));
        var session = Begin(cancellationToken, guests, rooms, bookings);
        var people = session.Add(guests, row => new HotelGuest(Id(row), row.FullName(), row.Email()));
        var accommodation = session.Add(rooms, row => new HotelRoom(Id(row), Id(row).ToString(System.Globalization.CultureInfo.InvariantCulture),
            row.Int(1, 4), decimal.Round(row.Decimal(50, 500), 2), row.CurrencyCode()));
        session.Add(bookings, row =>
        {
            var room = accommodation[(int)(row.Index % rooms)];
            var checkIn = row.Options.ReferenceDate.AddDays(-90 + (int)(row.Index / rooms) * 3);
            var nights = row.Int(1, 3);
            return new HotelBooking(Id(row), row.Pick(people).Id, room.Id, checkIn, checkIn.AddDays(nights),
                row.Int(1, room.Capacity), room.NightlyRate * nights, room.CurrencyCode);
        });
        return session.Finish();
    }

    /// <summary>Creates dining tables, menu items, restaurant checks and check lines.</summary>
    public ForgeDataset Restaurant(int tables = 12, int menuItems = 30, int checks = 100, int linesPerCheck = 3,
        CancellationToken cancellationToken = default)
    {
        generator.CheckCount(linesPerCheck);
        if (checks > 0 && linesPerCheck == 0) throw new ArgumentOutOfRangeException(nameof(linesPerCheck));
        RequireParent(checks, tables, nameof(tables));
        RequireParent(checks, menuItems, nameof(menuItems));
        var lineCount = Product(checks, linesPerCheck);
        var session = Begin(cancellationToken, tables, menuItems, checks, lineCount);
        var seating = session.Add(tables, row => new DiningTable(Id(row), row.Int(2, 8)));
        var menu = session.Add(menuItems, row => new MenuItem(Id(row), row.Pick(new[] { "Soup", "Salad", "Pasta", "Rice bowl", "Sandwich", "Cake", "Tea", "Juice" }),
            decimal.Round(row.Decimal(3, 50), 2), row.CurrencyCode()));
        var lines = session.Add(lineCount, row =>
        {
            var item = row.Pick(menu);
            var quantity = row.Int(1, 4);
            return new RestaurantLine(Id(row), (int)(row.Index / linesPerCheck) + 1, item.Id, quantity, item.Price, item.Price * quantity);
        });
        session.Add(checks, row =>
        {
            var table = row.Pick(seating);
            decimal total = 0;
            var offset = (int)row.Index * linesPerCheck;
            for (var i = 0; i < linesPerCheck; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                total += lines[offset + i].Total;
            }
            return new RestaurantCheck(Id(row), table.Id, RecentDate(row), row.Int(1, table.Capacity), total, row.CurrencyCode());
        });
        return session.Finish();
    }

    /// <summary>Creates support customers, agents, tickets and one initial message per ticket.</summary>
    public ForgeDataset CustomerSupport(int customers = 50, int agents = 8, int tickets = 150, CancellationToken cancellationToken = default)
    {
        RequireParent(tickets, customers, nameof(customers));
        RequireParent(tickets, agents, nameof(agents));
        var session = Begin(cancellationToken, customers, agents, tickets, tickets);
        var people = session.Add(customers, row => new SupportCustomer(Id(row), row.FullName(), row.Email()));
        var staff = session.Add(agents, row => new SupportAgent(Id(row), row.FullName(), row.Email()));
        var cases = session.Add(tickets, row =>
        {
            var opened = RecentDate(row);
            var resolved = row.Bool(.7);
            DateOnly? closed = resolved ? row.Date(opened, row.Options.ReferenceDate) : null;
            return new SupportTicket(Id(row), row.Pick(people).Id, row.Pick(staff).Id, row.Sentence(), opened, closed,
                resolved ? "Resolved" : "Open", row.Int(1, 4));
        });
        session.Add(tickets, row =>
        {
            var ticket = cases[(int)row.Index];
            return new SupportMessage(Id(row), ticket.Id, ticket.CustomerId, ticket.OpenedDate, row.Sentence());
        });
        return session.Finish();
    }

    /// <summary>Creates online learners, courses, lessons and distinct learner-lesson progress records.</summary>
    public ForgeDataset OnlineLearning(int learners = 50, int courses = 10, int lessonsPerCourse = 5, int progressRecords = 200,
        CancellationToken cancellationToken = default)
    {
        generator.CheckCount(lessonsPerCourse);
        var lessonCount = Product(courses, lessonsPerCourse);
        RequirePairs(progressRecords, learners, lessonCount, nameof(progressRecords));
        var session = Begin(cancellationToken, learners, courses, lessonCount, progressRecords);
        var students = session.Add(learners, row => new OnlineLearner(Id(row), row.FullName(), row.Email()));
        session.Add(courses, row => new OnlineCourse(Id(row), row.Sentence()));
        var lessons = session.Add(lessonCount, row => new OnlineLesson(Id(row), (int)(row.Index / lessonsPerCourse) + 1,
            (int)(row.Index % lessonsPerCourse) + 1, row.Sentence(), row.Int(5, 90)));
        session.Add(progressRecords, row =>
        {
            var learner = students[(int)(row.Index % learners)];
            var lesson = lessons[(int)((row.Index / learners + row.Index % learners) % lessons.Length)];
            var completed = row.Bool(.6);
            return new LessonProgress(Id(row), learner.Id, lesson.Id, completed, completed ? row.Int(0, 100) : null,
                completed ? RecentDate(row) : null);
        });
        return session.Finish();
    }

    /// <summary>Creates logistics customers, hubs, shipments and three ordered tracking events per shipment.</summary>
    public ForgeDataset Logistics(int customers = 30, int hubs = 5, int shipments = 100, CancellationToken cancellationToken = default)
    {
        RequireParent(shipments, customers, nameof(customers));
        if (shipments > 0 && hubs < 2) throw new ArgumentOutOfRangeException(nameof(hubs));
        var eventCount = Product(shipments, 3);
        var session = Begin(cancellationToken, customers, hubs, shipments, eventCount);
        var senders = session.Add(customers, row => new LogisticsCustomer(Id(row), row.FullName(), row.Email()));
        var sites = session.Add(hubs, row => new LogisticsHub(Id(row), row.Place().City));
        var parcels = session.Add(shipments, row =>
        {
            var origin = row.Int(0, hubs - 1);
            var destination = (origin + row.Int(1, hubs - 1)) % hubs;
            var sent = row.Options.ReferenceDate.AddDays(-row.Int(3, 90));
            return new Parcel(Id(row), row.Pick(senders).Id, sites[origin].Id, sites[destination].Id,
                "SHIP-" + Id(row).ToString(System.Globalization.CultureInfo.InvariantCulture), sent, sent.AddDays(2),
                decimal.Round(row.Decimal(.1m, 30), 2));
        });
        session.Add(eventCount, row =>
        {
            var parcel = parcels[(int)(row.Index / 3)];
            var stage = (int)(row.Index % 3);
            return new TrackingEvent(Id(row), parcel.Id, stage == 0 ? parcel.OriginHubId : parcel.DestinationHubId,
                parcel.SentDate.AddDays(stage), stage switch { 0 => "Accepted", 1 => "InTransit", _ => "Delivered" });
        });
        return session.Finish();
    }

    /// <summary>Creates fictional movies, auditoriums, nonoverlapping screenings and unique seat tickets.</summary>
    public ForgeDataset Cinema(int movies = 10, int auditoriums = 4, int screenings = 40, int tickets = 500, int seatsPerAuditorium = 100,
        CancellationToken cancellationToken = default)
    {
        generator.CheckCount(seatsPerAuditorium);
        RequireParent(screenings, movies, nameof(movies));
        RequirePairs(screenings, auditoriums, 90, nameof(screenings));
        RequirePairs(tickets, screenings, seatsPerAuditorium, nameof(tickets));
        var session = Begin(cancellationToken, movies, auditoriums, screenings, tickets);
        session.Add(movies, row => new CinemaMovie(Id(row), row.Sentence(), row.Int(80, 180)));
        session.Add(auditoriums, row => new CinemaAuditorium(Id(row), seatsPerAuditorium));
        var shows = session.Add(screenings, row =>
        {
            var day = row.Options.ReferenceDate.AddDays(-90 + (int)(row.Index / auditoriums));
            var starts = new DateTimeOffset(day.ToDateTime(new TimeOnly(18, 0), DateTimeKind.Utc));
            return new CinemaScreening(Id(row), row.Int(1, movies), (int)(row.Index % auditoriums) + 1, starts,
                decimal.Round(row.Decimal(5, 25), 2), row.CurrencyCode());
        });
        session.Add(tickets, row =>
        {
            var show = shows[(int)(row.Index % screenings)];
            var seat = (int)((row.Index / screenings + row.Index % screenings) % seatsPerAuditorium) + 1;
            return new CinemaTicket(Id(row), show.Id, seat, show.TicketPrice, show.CurrencyCode);
        });
        return session.Finish();
    }

    /// <summary>A hotel guest.</summary>
    public sealed record HotelGuest(int Id, string FullName, string Email);
    /// <summary>A hotel room and its capacity and rate.</summary>
    public sealed record HotelRoom(int Id, string Number, int Capacity, decimal NightlyRate, string CurrencyCode);
    /// <summary>A hotel stay with an exclusive checkout date.</summary>
    public sealed record HotelBooking(int Id, int GuestId, int RoomId, DateOnly CheckIn, DateOnly CheckOut, int Guests, decimal Total, string CurrencyCode);
    /// <summary>A restaurant table.</summary>
    public sealed record DiningTable(int Id, int Capacity);
    /// <summary>A synthetic menu item.</summary>
    public sealed record MenuItem(int Id, string Name, decimal Price, string CurrencyCode);
    /// <summary>A restaurant bill with party size and total.</summary>
    public sealed record RestaurantCheck(int Id, int TableId, DateOnly Date, int Guests, decimal Total, string CurrencyCode);
    /// <summary>A menu item on a restaurant bill.</summary>
    public sealed record RestaurantLine(int Id, int CheckId, int MenuItemId, int Quantity, decimal UnitPrice, decimal Total);
    /// <summary>A customer submitting support requests.</summary>
    public sealed record SupportCustomer(int Id, string FullName, string Email);
    /// <summary>A support agent.</summary>
    public sealed record SupportAgent(int Id, string FullName, string Email);
    /// <summary>A support ticket with consistent closure status and date.</summary>
    public sealed record SupportTicket(int Id, int CustomerId, int AgentId, string Subject, DateOnly OpenedDate, DateOnly? ClosedDate, string Status, int Priority);
    /// <summary>The initial customer message of a ticket.</summary>
    public sealed record SupportMessage(int Id, int TicketId, int CustomerId, DateOnly Date, string Body);
    /// <summary>An online learner.</summary>
    public sealed record OnlineLearner(int Id, string FullName, string Email);
    /// <summary>An online course.</summary>
    public sealed record OnlineCourse(int Id, string Title);
    /// <summary>A lesson in an online course.</summary>
    public sealed record OnlineLesson(int Id, int CourseId, int Number, string Title, int DurationMinutes);
    /// <summary>A learner's completion and optional score for one lesson.</summary>
    public sealed record LessonProgress(int Id, int LearnerId, int LessonId, bool Completed, int? Score, DateOnly? CompletedDate);
    /// <summary>A logistics customer.</summary>
    public sealed record LogisticsCustomer(int Id, string FullName, string Email);
    /// <summary>A logistics hub.</summary>
    public sealed record LogisticsHub(int Id, string City);
    /// <summary>A parcel traveling between distinct hubs.</summary>
    public sealed record Parcel(int Id, int CustomerId, int OriginHubId, int DestinationHubId, string TrackingNumber, DateOnly SentDate, DateOnly DeliveredDate, decimal WeightKg);
    /// <summary>A parcel tracking event.</summary>
    public sealed record TrackingEvent(int Id, int ParcelId, int HubId, DateOnly Date, string Status);
    /// <summary>A fictional movie.</summary>
    public sealed record CinemaMovie(int Id, string Title, int DurationMinutes);
    /// <summary>A cinema auditorium with a fixed seat capacity.</summary>
    public sealed record CinemaAuditorium(int Id, int Capacity);
    /// <summary>A movie screening.</summary>
    public sealed record CinemaScreening(int Id, int MovieId, int AuditoriumId, DateTimeOffset StartsAt, decimal TicketPrice, string CurrencyCode);
    /// <summary>A ticket for a unique seat at a screening.</summary>
    public sealed record CinemaTicket(int Id, int ScreeningId, int Seat, decimal Price, string CurrencyCode);
}
