using HBlog.Domain.Entities;
namespace HBlog.Domain.Repositories
{
    public interface IUserRepository
    {
        void Update(User user);
        Task<bool> SaveAllAsync();
        Task<IEnumerable<User>> GetUsersAsync();
        Task<User> GetUserByIdAsync(Guid id);
        Task<User> GetUserByUsernameAsync(string username);
        Task<User> GetUserByEmailAsync(string email);
        Task TouchLastActiveAsync(Guid id);
        Task<bool> SoftDeleteAsync(User user);
    }
}