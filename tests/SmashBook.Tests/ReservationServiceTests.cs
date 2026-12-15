using Microsoft.EntityFrameworkCore;
using SmashBook.Tests.Infrastructure;
using SmashBook.Web.Data;
using SmashBook.Web.Models;
using SmashBook.Web.Services;

namespace SmashBook.Tests;

public sealed class ReservationServiceTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly AppDbContext _db;
    private readonly RecordingNotifier _notifier = new();
    private readonly ReservationService _service;
    private readonly DateTime _tomorrow = TestData.LocalNow.Date.AddDays(1);

    public ReservationServiceTests()
    {
        _db = _database.CreateContext();
        _service = new ReservationService(_db, _notifier, new FixedTimeProvider(TestData.Now));
    }

    public void Dispose()
    {
        _db.Dispose();
        _database.Dispose();
    }

    [Fact]
    public async Task CreateAsync_FreeSlot_CreatesPendingReservationWithServicePrice()
    {
        var user = TestData.AddUser(_db);
        var slot = TestData.AddSlot(_db, TestData.ClayCourt, _tomorrow.AddHours(18));

        var result = await _service.CreateAsync(user.Id, slot.Id, "  Poproszę nowe piłki  ");

        Assert.True(result.Succeeded, result.Error);
        var reservation = await _db.Reservations.SingleAsync();
        Assert.Equal(ReservationStatus.Pending, reservation.Status);
        Assert.Equal(90m, reservation.TotalPrice);
        Assert.Equal(slot.StartTime, reservation.Date);
        Assert.Equal("Poproszę nowe piłki", reservation.Notes);
        Assert.Contains(("created", reservation.Id), _notifier.Events);
    }

    [Fact]
    public async Task CreateAsync_SlotInThePast_Fails()
    {
        var user = TestData.AddUser(_db);
        var slot = TestData.AddSlot(_db, TestData.ClayCourt, TestData.LocalNow.AddHours(-2));

        var result = await _service.CreateAsync(user.Id, slot.Id, null);

        Assert.False(result.Succeeded);
        Assert.Empty(_db.Reservations);
        Assert.Empty(_notifier.Events);
    }

    [Fact]
    public async Task CreateAsync_FullSlot_Fails()
    {
        var first = TestData.AddUser(_db, "first");
        var second = TestData.AddUser(_db, "second");
        var slot = TestData.AddSlot(_db, TestData.HardCourt, _tomorrow.AddHours(9));
        TestData.AddReservation(_db, first.Id, slot);

        var result = await _service.CreateAsync(second.Id, slot.Id, null);

        Assert.False(result.Succeeded);
        Assert.Equal(1, await _db.Reservations.CountAsync());
    }

    [Fact]
    public async Task CreateAsync_GroupSlot_AcceptsReservationsUpToCapacity()
    {
        var slot = TestData.AddSlot(_db, TestData.GroupTraining, _tomorrow.AddHours(18), capacity: 2, durationMinutes: 90);
        var users = new[] { "a", "b", "c" }.Select(id => TestData.AddUser(_db, id)).ToList();

        var results = new List<OperationResult>();
        foreach (var user in users)
        {
            results.Add(await _service.CreateAsync(user.Id, slot.Id, null));
        }

        Assert.True(results[0].Succeeded);
        Assert.True(results[1].Succeeded);
        Assert.False(results[2].Succeeded);
    }

    [Fact]
    public async Task CreateAsync_InactiveService_Fails()
    {
        var user = TestData.AddUser(_db);
        var slot = TestData.AddSlot(_db, TestData.InactiveGrassCourt, _tomorrow.AddHours(12));

        var result = await _service.CreateAsync(user.Id, slot.Id, null);

        Assert.False(result.Succeeded);
    }

    [Fact]
    public async Task CreateAsync_SameUserTwiceInGroupSlot_Fails()
    {
        var user = TestData.AddUser(_db);
        var slot = TestData.AddSlot(_db, TestData.GroupTraining, _tomorrow.AddHours(18), capacity: 4, durationMinutes: 90);

        var first = await _service.CreateAsync(user.Id, slot.Id, null);
        var second = await _service.CreateAsync(user.Id, slot.Id, null);

        Assert.True(first.Succeeded);
        Assert.False(second.Succeeded);
    }

    [Fact]
    public async Task CancelAsync_OwnFutureReservation_CancelsAndReleasesSlot()
    {
        var owner = TestData.AddUser(_db, "owner");
        var other = TestData.AddUser(_db, "other");
        var slot = TestData.AddSlot(_db, TestData.ClayCourt, _tomorrow.AddHours(10));
        var reservation = TestData.AddReservation(_db, owner.Id, slot, ReservationStatus.Approved);

        var cancel = await _service.CancelAsync(owner.Id, reservation.Id);
        var rebook = await _service.CreateAsync(other.Id, slot.Id, null);

        Assert.True(cancel.Succeeded, cancel.Error);
        Assert.Equal(ReservationStatus.Cancelled, (await _db.Reservations.FindAsync(reservation.Id))!.Status);
        Assert.True(rebook.Succeeded, rebook.Error);
    }

    [Fact]
    public async Task CancelAsync_ReservationOfAnotherUser_Fails()
    {
        var owner = TestData.AddUser(_db, "owner");
        var intruder = TestData.AddUser(_db, "intruder");
        var slot = TestData.AddSlot(_db, TestData.ClayCourt, _tomorrow.AddHours(10));
        var reservation = TestData.AddReservation(_db, owner.Id, slot);

        var result = await _service.CancelAsync(intruder.Id, reservation.Id);

        Assert.False(result.Succeeded);
        Assert.Equal(ReservationStatus.Pending, (await _db.Reservations.FindAsync(reservation.Id))!.Status);
    }

    [Fact]
    public async Task UpdateAsync_NewSlot_MovesReservationAndRequiresNewApproval()
    {
        var user = TestData.AddUser(_db);
        var oldSlot = TestData.AddSlot(_db, TestData.ClayCourt, _tomorrow.AddHours(10));
        var newSlot = TestData.AddSlot(_db, TestData.ClayCourt, _tomorrow.AddHours(15));
        var reservation = TestData.AddReservation(_db, user.Id, oldSlot, ReservationStatus.Approved);

        var result = await _service.UpdateAsync(user.Id, reservation.Id, newSlot.Id, "Zmiana planów");

        Assert.True(result.Succeeded, result.Error);
        var updated = (await _db.Reservations.FindAsync(reservation.Id))!;
        Assert.Equal(newSlot.Id, updated.TimeSlotId);
        Assert.Equal(newSlot.StartTime, updated.Date);
        Assert.Equal(ReservationStatus.Pending, updated.Status);
        Assert.Contains(("rescheduled", reservation.Id), _notifier.Events);
    }

    [Fact]
    public async Task UpdateAsync_SlotOfAnotherService_Fails()
    {
        var user = TestData.AddUser(_db);
        var slot = TestData.AddSlot(_db, TestData.ClayCourt, _tomorrow.AddHours(10));
        var otherServiceSlot = TestData.AddSlot(_db, TestData.HardCourt, _tomorrow.AddHours(11));
        var reservation = TestData.AddReservation(_db, user.Id, slot);

        var result = await _service.UpdateAsync(user.Id, reservation.Id, otherServiceSlot.Id, null);

        Assert.False(result.Succeeded);
        Assert.Equal(slot.Id, (await _db.Reservations.FindAsync(reservation.Id))!.TimeSlotId);
    }

    [Fact]
    public async Task ApproveAsync_PendingReservation_ApprovesAndNotifies()
    {
        var user = TestData.AddUser(_db);
        var slot = TestData.AddSlot(_db, TestData.ClayCourt, _tomorrow.AddHours(10));
        var reservation = TestData.AddReservation(_db, user.Id, slot);

        var result = await _service.ApproveAsync(reservation.Id, "Do zobaczenia!");

        Assert.True(result.Succeeded, result.Error);
        var approved = (await _db.Reservations.FindAsync(reservation.Id))!;
        Assert.Equal(ReservationStatus.Approved, approved.Status);
        Assert.Equal("Do zobaczenia!", approved.AdminComment);
        Assert.Contains(("status", reservation.Id), _notifier.Events);
    }

    [Fact]
    public async Task RejectAsync_AlreadyApprovedReservation_Fails()
    {
        var user = TestData.AddUser(_db);
        var slot = TestData.AddSlot(_db, TestData.ClayCourt, _tomorrow.AddHours(10));
        var reservation = TestData.AddReservation(_db, user.Id, slot, ReservationStatus.Approved);

        var result = await _service.RejectAsync(reservation.Id, "Za późno");

        Assert.False(result.Succeeded);
        Assert.Equal(ReservationStatus.Approved, (await _db.Reservations.FindAsync(reservation.Id))!.Status);
    }

    [Fact]
    public async Task GetSlotsAsync_ReturnsOnlyFutureSlotsWithOccupancy()
    {
        var user = TestData.AddUser(_db);
        var today = TestData.LocalNow.Date;
        TestData.AddSlot(_db, TestData.ClayCourt, today.AddHours(8));                 // już minął
        var taken = TestData.AddSlot(_db, TestData.ClayCourt, today.AddHours(12));
        var free = TestData.AddSlot(_db, TestData.ClayCourt, today.AddHours(13));
        TestData.AddReservation(_db, user.Id, taken);

        var slots = await _service.GetSlotsAsync(TestData.ClayCourt, DateOnly.FromDateTime(today));

        Assert.Equal(new[] { taken.Id, free.Id }, slots.Select(s => s.Id));
        Assert.False(slots[0].IsAvailable);
        Assert.True(slots[1].IsAvailable);
    }

    [Fact]
    public async Task GetAvailableDatesAsync_SkipsDaysWithoutFreeSlots()
    {
        var user = TestData.AddUser(_db);
        var fullDay = TestData.AddSlot(_db, TestData.ClayCourt, _tomorrow.AddHours(9));
        TestData.AddReservation(_db, user.Id, fullDay);
        TestData.AddSlot(_db, TestData.ClayCourt, _tomorrow.AddDays(1).AddHours(9));

        var dates = await _service.GetAvailableDatesAsync(
            TestData.ClayCourt,
            DateOnly.FromDateTime(TestData.LocalNow),
            DateOnly.FromDateTime(TestData.LocalNow.AddDays(7)));

        Assert.Equal(new[] { DateOnly.FromDateTime(_tomorrow.AddDays(1)) }, dates);
    }
}
