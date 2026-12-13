using ScoutApp.Api.Domain.Entities;
using ScoutApp.Api.Domain.Enums;

namespace ScoutApp.Tests.TestData;

/// <summary>
/// Dane testowe
/// </summary>
public static class Builders
{
    public const string Season = "2015/2016";
    public const string Competition = "Premier League";
    
    //Data w UTC ze względu na Postgres
    public static readonly DateTime TestTime = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);

    public static Player NewPlayer(
        string lastName, Position position = Position.Forward, DataSource source = DataSource.Import) =>
        new()
        {
            FirstName = "Test",
            LastName = lastName,
            Position = position,
            Source = source,
            ExternalId = source == DataSource.Import ? $"test:{lastName}" : null,
            CreatedAt = TestTime,
            UpdatedAt = TestTime,
        };

    public static PlayerSeasonStats NewStats(int minutes, int goals = 0, int matches = 10) =>
        new()
        {
            Season = Season,
            Competition = Competition,
            Minutes = minutes,
            Goals = goals,
            Matches = matches,
        };

    public static Note NewNote(string content, DateTime createdAt) =>
        new()
        {
            Content = content,
            CreatedAt = createdAt,
            UpdatedAt = createdAt,
        };
}