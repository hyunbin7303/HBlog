using AutoMapper;
using HBlog.Contract.Common;
using HBlog.Contract.DTOs;
using HBlog.Domain.Entities;
using HBlog.Domain.Repositories;

namespace HBlog.Application.Services
{
    public class UserService : BaseService ,IUserService
    {
        private readonly IUserRepository _userRepository;
        public UserService(IMapper mapper, IUserRepository userRepository) : base(mapper)
        {
            this._userRepository = userRepository;
        }   

        public async Task<ServiceResult<UserDto>> GetMembersByUsernameAsync(string username)
        {
            User user = await _userRepository.GetUserByUsernameAsync(username);
            if (user is null)
                return ServiceResult.Fail<UserDto>(msg: "Failed to get user");

            UserDto userDto = _mapper.Map<UserDto>(user);
            return ServiceResult.Success(userDto);
        }
        public async Task<ServiceResult<UserDto>> GetMemberByEmailAsync(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return ServiceResult.Fail<UserDto>(msg: "Email is required");

            User user = await _userRepository.GetUserByEmailAsync(email);
            if (user is null || user.IsDeleted)
                return ServiceResult.Fail<UserDto>(msg: "User not found");

            return ServiceResult.Success(_mapper.Map<UserDto>(user));
        }

        public async Task<ServiceResult> DeleteMemberAsync(Guid id)
        {
            User user = await _userRepository.GetUserByIdAsync(id);
            if (user is null)
                return ServiceResult.Success(msg: "User not found (already deleted)");

            await _userRepository.SoftDeleteAsync(user);
            return ServiceResult.Success(msg: "User deleted");
        }

        public async Task<bool> UpdateMemberAsync(UserUpdateDto user)
        {
            UserUpdateDto userUpdateDto = new UserUpdateDto();
            _mapper.Map(userUpdateDto, user);
            if (await _userRepository.SaveAllAsync()) return true;

            return false;

        }
    }
}
