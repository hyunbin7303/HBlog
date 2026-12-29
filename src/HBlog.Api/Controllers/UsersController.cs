using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using HBlog.Infrastructure.Extensions;
using HBlog.Application.Services;
using HBlog.Contract.DTOs;

namespace HBlog.Api.Controllers
{
    [Authorize]
    public class UsersController : BaseApiController
    {
        private readonly IUserService _userService;
        public UsersController(IUserService userService)
        {
            _userService = userService;
        }

        /// <summary>Returns your own profile; other people's are not visible.</summary>
        [HttpGet("users/{username}")]
        public async Task<ActionResult<AccountDto>> GetUser(string username)
        {
            if (!string.Equals(username, User.GetUsername(), StringComparison.OrdinalIgnoreCase))
                return NotFound($"Input user: {username} cannot find.");

            var user = await _userService.GetMembersByUsernameAsync(User.GetUsername());
            if (user.Value is null)
                return NotFound($"Input user: {username} cannot find.");

            return Ok(user);
        }

        [HttpGet("users/by-email")]
        [Authorize(Roles = "Admin")]
        public async Task<ActionResult<UserDto>> GetUserByEmail([FromQuery] string email)
        {
            if (string.IsNullOrWhiteSpace(email))
                return BadRequest("email query parameter is required.");

            var result = await _userService.GetMemberByEmailAsync(email);
            if (result.Value is null)
                return NotFound($"No user found for email: {email}");

            return Ok(result.Value);
        }

        [HttpDelete("users/{id:guid}")]
        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> DeleteUser(Guid id)
        {
            await _userService.DeleteMemberAsync(id);
            return NoContent();
        }

        [HttpPut("users")]
        public async Task<IActionResult> Update(UserUpdateDto userUpdateDto)
        {
            if (userUpdateDto is null)
                return BadRequest("Member Update Properties are Empty.");

            var user = await _userService.GetMembersByUsernameAsync(User.GetUsername());
            if (user.Value is null) return NotFound();

            var result = await _userService.UpdateMemberAsync(userUpdateDto);

            return BadRequest("Failed to update user");
        }
    }
}
