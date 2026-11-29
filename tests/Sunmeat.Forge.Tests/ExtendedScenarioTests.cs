using static Sunmeat.Forge.ForgeScenarios;

namespace Sunmeat.Forge.Tests;

public sealed class ExtendedScenarioTests
{
    [Fact]
    public void HotelBookingsHaveCapacityPriceAndNoOverlaps()
    {
        var data = Forge.Create(42).Scenarios().Hotel(5, 3, 90);
        var rooms = data.Table<HotelRoom>().ToDictionary(x => x.Id);
        var guests = data.Table<HotelGuest>().Select(x => x.Id).ToHashSet();
        foreach (var group in data.Table<HotelBooking>().GroupBy(x => x.RoomId))
        {
            HotelBooking? previous = null;
            foreach (var booking in group.OrderBy(x => x.CheckIn))
            {
                var room = rooms[booking.RoomId];
                Assert.Contains(booking.GuestId, guests);
                Assert.InRange(booking.Guests, 1, room.Capacity);
                Assert.Equal(room.NightlyRate * (booking.CheckOut.DayNumber - booking.CheckIn.DayNumber), booking.Total);
                if (previous is not null) Assert.True(previous.CheckOut <= booking.CheckIn);
                previous = booking;
            }
        }
    }

    [Fact]
    public void RestaurantChecksMatchMenuAndCapacity()
    {
        var data = Forge.Create(42).Scenarios().Restaurant(3, 5, 10, 4);
        var menu = data.Table<MenuItem>().ToDictionary(x => x.Id);
        var tables = data.Table<DiningTable>().ToDictionary(x => x.Id);
        var checks = data.Table<RestaurantCheck>();
        var lines = data.Table<RestaurantLine>();
        Assert.Equal(40, lines.Count);
        Assert.All(lines, line =>
        {
            Assert.Equal(menu[line.MenuItemId].Price, line.UnitPrice);
            Assert.Equal(line.Quantity * line.UnitPrice, line.Total);
            Assert.Contains(checks, check => check.Id == line.CheckId);
        });
        Assert.All(checks, check =>
        {
            Assert.InRange(check.Guests, 1, tables[check.TableId].Capacity);
            var own = lines.Where(line => line.CheckId == check.Id).ToArray();
            Assert.Equal(4, own.Length);
            Assert.Equal(own.Sum(line => line.Total), check.Total);
        });
    }

    [Fact]
    public void SupportTicketsHaveValidAssignmentsAndStatus()
    {
        var data = Forge.Create(42).Scenarios().CustomerSupport(4, 2, 30);
        var customers = data.Table<SupportCustomer>().Select(x => x.Id).ToHashSet();
        var agents = data.Table<SupportAgent>().Select(x => x.Id).ToHashSet();
        var messages = data.Table<SupportMessage>().ToDictionary(x => x.TicketId);
        Assert.All(data.Table<SupportTicket>(), ticket =>
        {
            Assert.Contains(ticket.CustomerId, customers);
            Assert.Contains(ticket.AgentId, agents);
            Assert.Equal(ticket.Status == "Resolved", ticket.ClosedDate.HasValue);
            if (ticket.ClosedDate is DateOnly date) Assert.True(date >= ticket.OpenedDate);
            Assert.Equal(ticket.CustomerId, messages[ticket.Id].CustomerId);
            Assert.Equal(ticket.OpenedDate, messages[ticket.Id].Date);
        });
    }

    [Fact]
    public void OnlineLearningUsesUniquePairsAndCompletionMetadata()
    {
        var data = Forge.Create(42).Scenarios().OnlineLearning(4, 2, 3, 24);
        var learners = data.Table<OnlineLearner>().Select(x => x.Id).ToHashSet();
        var courses = data.Table<OnlineCourse>().Select(x => x.Id).ToHashSet();
        var lessons = data.Table<OnlineLesson>().ToDictionary(x => x.Id);
        Assert.All(lessons.Values, lesson => Assert.Contains(lesson.CourseId, courses));
        var progress = data.Table<LessonProgress>();
        Assert.Equal(24, progress.Select(x => (x.LearnerId, x.LessonId)).Distinct().Count());
        Assert.All(progress, row =>
        {
            Assert.Contains(row.LearnerId, learners);
            Assert.True(lessons.ContainsKey(row.LessonId));
            Assert.Equal(row.Completed, row.Score.HasValue);
            Assert.Equal(row.Completed, row.CompletedDate.HasValue);
            if (row.Score is int score) Assert.InRange(score, 0, 100);
        });
    }

    [Fact]
    public void LogisticsTrackingFollowsDistinctHubsAndOrderedEvents()
    {
        var data = Forge.Create(42).Scenarios().Logistics(4, 2, 10);
        var customers = data.Table<LogisticsCustomer>().Select(x => x.Id).ToHashSet();
        var hubs = data.Table<LogisticsHub>().Select(x => x.Id).ToHashSet();
        var parcels = data.Table<Parcel>();
        var tracking = data.Table<TrackingEvent>();
        Assert.Equal(30, tracking.Count);
        Assert.Equal(10, parcels.Select(x => x.TrackingNumber).Distinct().Count());
        Assert.All(parcels, parcel =>
        {
            Assert.Contains(parcel.CustomerId, customers);
            Assert.Contains(parcel.OriginHubId, hubs);
            Assert.Contains(parcel.DestinationHubId, hubs);
            Assert.NotEqual(parcel.OriginHubId, parcel.DestinationHubId);
            var events = tracking.Where(x => x.ParcelId == parcel.Id).OrderBy(x => x.Date).ToArray();
            Assert.Equal(["Accepted", "InTransit", "Delivered"], events.Select(x => x.Status));
            Assert.Equal(parcel.SentDate, events[0].Date);
            Assert.Equal(parcel.DeliveredDate, events[2].Date);
        });
    }

    [Fact]
    public void CinemaTicketsUseUniqueSeatsAndScreeningPrices()
    {
        var data = Forge.Create(42).Scenarios().Cinema(4, 2, 5, 30, 6);
        var movies = data.Table<CinemaMovie>().Select(x => x.Id).ToHashSet();
        var halls = data.Table<CinemaAuditorium>().ToDictionary(x => x.Id);
        var shows = data.Table<CinemaScreening>().ToDictionary(x => x.Id);
        Assert.Equal(5, shows.Values.Select(x => (x.AuditoriumId, x.StartsAt)).Distinct().Count());
        Assert.All(shows.Values, show => Assert.Contains(show.MovieId, movies));
        var tickets = data.Table<CinemaTicket>();
        Assert.Equal(30, tickets.Select(x => (x.ScreeningId, x.Seat)).Distinct().Count());
        Assert.All(tickets, ticket =>
        {
            var show = shows[ticket.ScreeningId];
            Assert.InRange(ticket.Seat, 1, halls[show.AuditoriumId].Capacity);
            Assert.Equal(show.TicketPrice, ticket.Price);
            Assert.Equal(show.CurrencyCode, ticket.CurrencyCode);
        });
        Assert.Equal(tickets.ToArray(), Forge.Create(42).Scenarios().Cinema(4, 2, 5, 30, 6).Table<CinemaTicket>().ToArray());
    }

    [Fact]
    public void ExtendedScenariosRespectBudgetsAndEmptyTables()
    {
        var scenarios = Forge.Create(new ForgeOptions { Seed = 42, MaxRows = 10 }).Scenarios();
        Assert.Empty(scenarios.Hotel(0, 0, 0).Table<HotelBooking>());
        Assert.Empty(scenarios.Restaurant(0, 0, 0, 0).Table<RestaurantLine>());
        Assert.Empty(scenarios.CustomerSupport(0, 0, 0).Table<SupportMessage>());
        Assert.Empty(scenarios.OnlineLearning(0, 0, 0, 0).Table<LessonProgress>());
        Assert.Empty(scenarios.Logistics(0, 0, 0).Table<TrackingEvent>());
        Assert.Empty(scenarios.Cinema(0, 0, 0, 0, 0).Table<CinemaTicket>());
        Assert.Throws<ArgumentOutOfRangeException>(() => scenarios.Hotel(1, 1, 31));
        Assert.Throws<ArgumentOutOfRangeException>(() => scenarios.Restaurant(1, 1, 4, 3));
        Assert.Throws<ArgumentOutOfRangeException>(() => scenarios.CustomerSupport(1, 0, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => scenarios.OnlineLearning(1, 1, 1, 2));
        Assert.Throws<ArgumentOutOfRangeException>(() => scenarios.Logistics(1, 1, 1));
        Assert.Throws<ArgumentOutOfRangeException>(() => scenarios.Cinema(1, 1, 1, 3, 2));
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => scenarios.Hotel(1, 1, 1, cancellation.Token));
    }
}
