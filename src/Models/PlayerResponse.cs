namespace Models;

public class PlayerResponse(Guid id, string name, string lastName, string email, string nickname, int elo)
{
    public Guid Id { get; } = id;

    public string Name { get; } = name;

    public string LastName { get; } = lastName;

    public string Email { get; } = email;

    public string Nickname { get; } = nickname;

    public int Elo { get; } = elo;
}
