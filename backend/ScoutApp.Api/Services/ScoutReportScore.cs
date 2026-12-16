namespace ScoutApp.Api.Services;

///<summary>Ocena zbiorcza raportu skauta</summary>
public static class ScoutReportScore
{
    ///<summary>Średnia z wystawionych ocen</summary>
    public static double? Average(params int?[] ratings)
    {
        var given = ratings.Where(r => r.HasValue).Select(r => r!.Value).ToList();
        return given.Count == 0 ? null : Math.Round(given.Average(), 1);
    }
}