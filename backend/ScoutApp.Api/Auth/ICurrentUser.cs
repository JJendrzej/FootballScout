namespace ScoutApp.Api.Auth;

///<summary>zalogowany użytkownik bieżącego żądania, z tokenu JWT</summary>
public interface ICurrentUser
{
    int UserId { get; }
    bool IsAdmin { get; }

    ///<summary>wpis może zmienić tylko autor lub admin</summary>
    bool CanModify(int? authorId) => IsAdmin || authorId == UserId;
}
