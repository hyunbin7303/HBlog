using AutoMapper;
using HBlog.Contract.DTOs;
using HBlog.Domain.Common.Extensions;
using HBlog.Domain.Entities;

namespace HBlog.Application.Automapper
{
    public class AutoMapperProfiles : Profile
    {
        public AutoMapperProfiles()
        {

            CreateMap<User, UserDto>()
                .ForMember(dest => dest.PhotoUrl, opt => opt.MapFrom(src => src.Photos.FirstOrDefault(x => x.IsMain).Url))
                .ForMember(dest => dest.Age, opt => opt.MapFrom(src => src.DateOfBirth.CalculateAge()));

            CreateMap<Photo, PhotoDto>();

            CreateMap<UserUpdateDto, User>();
            CreateMap<RegisterDto, User>();
        }
    }
}