using HBlog.Contract.Common;
using HBlog.Contract.DTOs;

namespace HBlog.Application.Services
{
    public interface IUserService
    {
        Task<bool> UpdateMemberAsync(UserUpdateDto User);
        Task<ServiceResult<UserDto>> GetMembersByUsernameAsync(string username);
        Task<ServiceResult<UserDto>> GetMemberByEmailAsync(string email);
        Task<ServiceResult> DeleteMemberAsync(Guid id);
    }
}
