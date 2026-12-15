using System.Text.RegularExpressions;
using SmashBook.Web.Infrastructure;
using SmashBook.Web.Models;

namespace SmashBook.Tests;

public sealed class FormattingTests
{
    // ICU/NLS używają twardych spacji – normalizujemy je do zwykłych.
    private static string Normalize(string value) => Regex.Replace(value, @"\s", " ");

    [Theory]
    [InlineData(1, "1 termin")]
    [InlineData(2, "2 terminy")]
    [InlineData(5, "5 terminów")]
    [InlineData(12, "12 terminów")]
    [InlineData(22, "22 terminy")]
    public void Plural_UsesPolishGrammar(int count, string expected) =>
        Assert.Equal(expected, count.Plural("termin", "terminy", "terminów"));

    [Theory]
    [InlineData(45, "45 min")]
    [InlineData(60, "1 h")]
    [InlineData(90, "1 h 30 min")]
    [InlineData(120, "2 h")]
    public void ToDuration_FormatsMinutes(int minutes, string expected) =>
        Assert.Equal(expected, minutes.ToDuration());

    [Fact]
    public void ToPln_FormatsWholeAndFractionalAmounts()
    {
        Assert.Equal("90 zł", Normalize(90m.ToPln()));
        Assert.Equal("79,50 zł", Normalize(79.5m.ToPln()));
    }

    [Theory]
    [InlineData(ReservationStatus.Pending, true)]
    [InlineData(ReservationStatus.Approved, true)]
    [InlineData(ReservationStatus.Rejected, false)]
    [InlineData(ReservationStatus.Cancelled, false)]
    public void IsActive_OnlyPendingAndApprovedBlockTheSlot(ReservationStatus status, bool expected) =>
        Assert.Equal(expected, status.IsActive());
}
