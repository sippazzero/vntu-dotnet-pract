namespace CarService.BLL.Authentication;

public interface ICurrentUser
{
    int UserId { get; }
    string Role { get; }
}
