using ScoutApp.Api.Dtos;

namespace ScoutApp.Api.Services;

public interface IMetaService
{
    ///<summary>Słowniki dla frontendu: pozycje, lepsza noga, katalog metryk, ustawienia sezonu</summary>
    MetaDto GetMeta();
}
