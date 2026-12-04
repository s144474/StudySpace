using Microsoft.AspNetCore.Identity;
using StudySpace.Models;

namespace StudySpace.Services;

public class UserStore
{
    public object SyncRoot { get; } = new();

    public List<User> Users { get; } = new();

    private int _userId;
    public int NextUserId() => ++_userId;

    public UserStore(IPasswordHasher<User> hasher) => Seed(hasher);

    private void Seed(IPasswordHasher<User> hasher)
    {
        AddUser(hasher, "Dr. Salim Al-Busaidi", "admin@squ.edu.om", "Admin@123", UserRole.Admin);
        AddUser(hasher, "Ghassan Almawali", "student@student.squ.edu.om", "Student@123", UserRole.Student);
        AddUser(hasher, "Almustafa AlAmri", "almustafa@student.squ.edu.om", "Student@123", UserRole.Student);
    }

    private void AddUser(IPasswordHasher<User> hasher, string name, string email, string password, UserRole role)
    {
        var user = new User(NextUserId(), name, email, string.Empty, role);
        user.PasswordHash = hasher.HashPassword(user, password);
        Users.Add(user);
    }
}
