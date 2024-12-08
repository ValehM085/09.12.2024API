using AutoMapper;
using Domain.Entities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using Org.BouncyCastle.Asn1.Ocsp;
using Repository.Exceptions;
using Service.Helpers.DTOs.Account;
using Service.Helpers.Enums;
using Service.Helpers.Responses;
using Service.Services.Interfaces;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Web;

namespace Service.Services
{
    public class AccountService : IAccountService
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        private readonly IMapper _mapper;
        private readonly IConfiguration _configuration;
        private readonly IEmailService _emailService;

        public AccountService(UserManager<AppUser> userManager,
                              RoleManager<IdentityRole> roleManager,
                              IMapper mapper,
                              IConfiguration configuration,
                              IEmailService emailService)
        {
            _mapper = mapper;
            _userManager = userManager; 
            _roleManager = roleManager;
            _configuration = configuration;
            _emailService = emailService;
        }


        public async Task<EmailConfirmationResponse> SendEmail(string email, string subject)
        {
            var user = await _userManager.FindByEmailAsync(email);

            string token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
            string encodedToken = Uri.EscapeDataString(token);

            string html = string.Empty;

            string url = $"https://localhost:7058/api/ui/Account/EmailConfirm?userId={user.Id}&token={encodedToken}";

            using (StreamReader reader = new("C:\\Users\\Valeh\\Desktop\\CODE PB102\\09.12.2024 API\\Service\\Helpers\\Templates\\EmailVerification.html"))
            {
                html = reader.ReadToEnd();
            }
            html = html.Replace("{{confirmlink}}", url).Replace("{##username##}", user.UserName);

            _emailService.Send(user.Email, "Register Confirmation", html);
            return new EmailConfirmationResponse()
            {
                HasError = false,
                ErrorMessages = new List<string> { "Please check email Address"}
            };
        }
        public async Task<EmailConfirmationResponse> EmailConfirm(string userId, string token)
        {
            var user = await _userManager.FindByIdAsync(userId) ?? throw new NotFoundException(ExceptionMessages.NotFoundMessage);
            string decodedToken = Uri.UnescapeDataString(token);
            var result = await _userManager.ConfirmEmailAsync(user, decodedToken);

            if (!result.Succeeded)
            {
                return new EmailConfirmationResponse()
                {
                    HasError = true,
                    ErrorMessages = new List<string> { "Email Confirmation Failed" }
                };
            }

            return new EmailConfirmationResponse()
            {
                HasError = false,
                ErrorMessages = new List<string> { "Email Confirmation Success" }
            };
        }



        public async Task<bool> AddRoleAsync(string userId, string roleId)
        {
            var user = await _userManager.FindByIdAsync(userId);
            if (user is null) throw new NotFoundException("User Not found");

            var role = await _roleManager.FindByIdAsync(roleId);
            if (user is null) throw new NotFoundException("Role Not Found");

            var hasRole = await _userManager.IsInRoleAsync(user,role.Name);

            if (hasRole)
            {
                return false;
            }
            await _userManager.AddToRoleAsync(user, role.Name);

            return true;
        }

        public async Task DeleteUserByIdAsync(string id)
        {
            var user = await _userManager.FindByIdAsync(id);

            if (user is null) throw new NotFoundException(ExceptionMessages.NotFoundMessage);

            await _userManager.DeleteAsync(user);
        }

        public async Task DeleteUsersAsync()
        {
            var users = await _userManager.Users.ToListAsync();

            foreach (var user in users)
            {
                await _userManager.DeleteAsync(user);
            }
        }

        public async Task<ICollection<RoleDto>> GetRolesAsync()
        {
            var roles = await _roleManager.Roles.ToListAsync();

            return _mapper.Map<ICollection<RoleDto>>(roles);
        }

        public async Task<UserDto> GetUserByIdAsync(string id)
        {
            var user = await _userManager.FindByIdAsync(id);

            return _mapper.Map<UserDto>(user) ?? throw new NotFoundException(ExceptionMessages.NotFoundMessage);
        }
        public async Task<AppUser> GetUserByUsernameAsync(string username)
        {
            var user = await _userManager.FindByNameAsync(username);

            return user;
        }
        public async Task<IEnumerable<UserDto>> GetUsersAsync()
        {
            var users = await _userManager.Users.ToListAsync();
            return _mapper.Map<IEnumerable<UserDto>>(users);
        }

        

        public async Task<SignInResponse> SignInAsync(SignInDto user)
        {
            var findUser = await _userManager.FindByEmailAsync(user.Email);

            if (findUser is null) return new SignInResponse { HasError = true,ErrorMessages = {"Login Failed"}, token = null };

            var hasTrueLogin = await _userManager.CheckPasswordAsync(findUser, user.Password);

            if (!hasTrueLogin)
            {
                return new SignInResponse { HasError = true, ErrorMessages = { "Login Failed" }, token = null };
            }
            var roles = await _userManager.GetRolesAsync(findUser);
            string token = GenerateJwtToken(findUser.UserName, roles.ToList());

            return new SignInResponse { HasError = false, ErrorMessages = null, token = token };
        }

        public async Task<SignUpResponse> SignUpAsync(SignUpDto user)
        {
            var newUser = new AppUser
            {
                UserName = user.UserName,
                Email = user.Email,
                FullName = user.FullName
            };
            var result = await _userManager.CreateAsync(newUser, user.Password);
            await _userManager.AddToRoleAsync(newUser, Roles.Admin.ToString());
            if (!result.Succeeded)
            {
                return new SignUpResponse { HasError = true, ErrorMessages = result.Errors.Select(x => x.Description) };
            }
            return new SignUpResponse { HasError = false ,ErrorMessages = null};
        }




        private string GenerateJwtToken(string username, List<string> roles)
        {
            var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, username),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            new Claim(ClaimTypes.NameIdentifier, username)
        };

            roles.ForEach(role =>
            {
                claims.Add(new Claim(ClaimTypes.Role, role));
            });

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["JwtKey"]));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
            var expires = DateTime.Now.AddDays(Convert.ToDouble(_configuration["JwtExpireDays"]));

            var token = new JwtSecurityToken(
                _configuration["JwtIssuer"],
                _configuration["JwtIssuer"],
                claims,
                expires: expires,
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

    }
}
