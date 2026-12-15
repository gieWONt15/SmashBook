using Microsoft.EntityFrameworkCore;
using SmashBook.Tests.Infrastructure;
using SmashBook.Web.Data;
using SmashBook.Web.Models;
using SmashBook.Web.Services;

namespace SmashBook.Tests;

public sealed class TimeSlotServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly AppDbContext _db;
    private readonly TimeSlotService _service;

    // Poniedziałek 21.12.2026 – niedziela 27.12.2026
    private static readonly DateOnly Monday = new(2026, 12, 21);
    private static readonly DateOnly Sunday = new(2026, 12, 27);

    public TimeSlotServiceTests()
    {
        _db = _database.CreateContext();
        _service = new TimeSlotService(_db, new FixedTimeProvider(TestData.Now));
    }

    public void Dispose()
    {
        _db.Dispose();
        _database.Dispose();
    }

    private static SlotGenerationRequest Request(params DayOfWeek[] days) =>
        new(TestData.ClayCourt, Monday, Sunday, days, new TimeOnly(8, 0), new TimeOnly(11, 0), Capacity: 1);

    [Fact]
    public async Task GenerateAsync_CreatesSlotsForSelectedDaysAndHours()
    {
        var result = await _service.GenerateAsync(Request(DayOfWeek.Monday, DayOfWeek.Wednesday));

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal(6, result.Created); // 2 dni × (8:00, 9:00, 10:00)
        Assert.Equal(0, result.SkippedOverlapping);

        var starts = await _db.TimeSlots.OrderBy(t => t.StartTime).Select(t => t.StartTime).ToListAsync();
        Assert.All(starts, start => Assert.Contains(start.DayOfWeek, new[] { DayOfWeek.Monday, DayOfWeek.Wednesday }));
        Assert.Equal(Monday.ToDateTime(new TimeOnly(8, 0)), starts[0]);
    }

    [Fact]
    public async Task GenerateAsync_SkipsSlotsOverlappingExistingOnes()
    {
        TestData.AddSlot(_db, TestData.ClayCourt, Monday.ToDateTime(new TimeOnly(9, 0)));

        var result = await _service.GenerateAsync(Request(DayOfWeek.Monday));

        Assert.True(result.Succeeded, result.Error);
        Assert.Equal(2, result.Created);
        Assert.Equal(1, result.SkippedOverlapping);
        Assert.Equal(3, await _db.TimeSlots.CountAsync());
    }

    [Fact]
    public async Task GenerateAsync_EndBeforeStart_ReturnsError()
    {
        var request = Request(DayOfWeek.Monday) with { DayStart = new TimeOnly(12, 0), DayEnd = new TimeOnly(9, 0) };

        var result = await _service.GenerateAsync(request);

        Assert.False(result.Succeeded);
        Assert.Empty(_db.TimeSlots);
    }

    [Fact]
    public async Task CreateAsync_OverlappingSlot_Fails()
    {
        TestData.AddSlot(_db, TestData.ClayCourt, Monday.ToDateTime(new TimeOnly(9, 0)));

        var result = await _service.CreateAsync(TestData.ClayCourt, Monday.ToDateTime(new TimeOnly(9, 30)), capacity: 1);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task DeleteAsync_SlotWithActiveReservation_Fails()
    {
        var user = TestData.AddUser(_db);
        var slot = TestData.AddSlot(_db, TestData.ClayCourt, Monday.ToDateTime(new TimeOnly(9, 0)));
        TestData.AddReservation(_db, user.Id, slot, ReservationStatus.Approved);

        var result = await _service.DeleteAsync(slot.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(1, await _db.TimeSlots.CountAsync());
    }

    [Fact]
    public async Task DeleteAsync_EmptySlot_RemovesIt()
    {
        var slot = TestData.AddSlot(_db, TestData.ClayCourt, Monday.ToDateTime(new TimeOnly(9, 0)));

        var result = await _service.DeleteAsync(slot.Id);

        Assert.True(result.Succeeded, result.Error);
        Assert.Empty(_db.TimeSlots);
    }
}
