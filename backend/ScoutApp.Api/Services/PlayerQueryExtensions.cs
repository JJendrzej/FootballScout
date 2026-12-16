using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using ScoutApp.Api.Domain.Entities;
using ScoutApp.Api.Dtos;
using ScoutApp.Api.Domain.Enums;

namespace ScoutApp.Api.Services;

/// <summary>
/// Budowanie zapytania listy zawodnikow: filtry i sortowanie
/// </summary>
internal static class PlayerQueryExtensions
{
    public static IQueryable<Player> ApplyFilters(this IQueryable<Player> query, PlayerQuery q, string season)
    {
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            var term = $"%{q.Search.Trim()}%";
            query = query.Where(p=>
                EF.Functions.ILike(p.FirstName + " " + p.LastName, term) ||
                EF.Functions.ILike(p.LastName + " " + p.FirstName, term));
        }
        if (q.Position is not null) query = query.Where(p => p.Position == q.Position);
        if (q.TeamId is not null) query = query.Where(p => p.TeamId == q.TeamId);
        if (q.Source is not null) query = query.Where(p => p.Source == q.Source);
        if (q.WatchedOnly) query = query.Where(p => p.WatchlistEntry != null);
        if (q.MinMinutes is > 0)
            query = query.Where(p => p.SeasonStats.Any(s => s.Season == season && s.Minutes >= q.MinMinutes));
        return query;
    }

    public static IQueryable<Player> ApplySort(this IQueryable<Player> query, string? sort, bool desc, string season)
    {
        switch (sort?.ToLowerInvariant())
        {
            case "team":
                return desc
                    ? query.OrderByDescending(p => p.Team != null ? p.Team.Name : p.ClubName).ThenBy(p => p.LastName)
                    : query.OrderBy(p => p.Team != null ? p.Team.Name : p.ClubName).ThenBy(p => p.LastName);
            case "position":
                return SortByPosition(query, desc);
            case "minutes":
                return SortByStat(query, p => p.SeasonStats.Where(s => s.Season == season).Select(s => (double?)s.Minutes).FirstOrDefault(), desc, season);
            case "goals":
                return SortByStat(query, p => p.SeasonStats.Where(s => s.Season == season).Select(s => (double?)s.Goals).FirstOrDefault(), desc, season);
            case "matches":
                return SortByStat(query, p => p.SeasonStats.Where(s => s.Season == season).Select(s => (double?)s.Matches).FirstOrDefault(), desc, season);
            case "assists":
                return SortByStat(query, p => p.SeasonStats.Where(s => s.Season == season).Select(s => (double?)s.Assists).FirstOrDefault(), desc, season);
            default:
                return desc
                    ? query.OrderByDescending(p => p.LastName).ThenByDescending(p => p.FirstName)
                    : query.OrderBy(p => p.LastName).ThenBy(p => p.FirstName);
        }
    }

    ///<summary>sortowanie po pozycji</summary>
    private static IQueryable<Player> SortByPosition(IQueryable<Player> query, bool desc)
    {
        Expression<Func<Player, int>> fieldOrder = p =>
            p.Position == Position.Goalkeeper ? 0 :
            p.Position == Position.CentreBack ? 1 :
            p.Position == Position.FullBack ? 2 :
            p.Position == Position.DefensiveMidfielder ? 3 :
            p.Position == Position.CentralMidfielder ? 4 :
            p.Position == Position.AttackingMidfielder ? 5 :
            p.Position == Position.Winger ? 6 : 7;

        var ordered = desc ? query.OrderByDescending(fieldOrder) : query.OrderBy(fieldOrder);
        return ordered.ThenBy(p => p.DetailedPosition).ThenBy(p => p.LastName);
    }

    ///<summary>Zawodnicy bez statystyk zawsze na końcu, niezależnie od kierunku</summary>
    private static IQueryable<Player> SortByStat(
        IQueryable<Player> query, Expression<Func<Player, double?>> key, bool desc, string season)
    {
        var ordered = query.OrderBy(p => !p.SeasonStats.Any(s => s.Season == season));
        ordered = desc ? ordered.ThenByDescending(key) : ordered.ThenBy(key);
        return ordered.ThenBy(p => p.LastName);
    }
}
