using Domain.Entities;
using Microsoft.AspNetCore.Mvc;
using Service.Helpers.DTOs.Account;
using Service.Services.Interfaces;

namespace Onion_Api.Controllers.UI
{
    public class AccountController : BaseController
    {
        private readonly IAccountService _accountService;

        public AccountController(IAccountService accountService)
        {
            _accountService = accountService;
        }
        [HttpPost]
        public async Task<IActionResult> SignUp([FromBody] SignUpDto request)
        {
            var result = await _accountService.SignUpAsync(request);

            if (result.HasError)
            {
                return BadRequest(result);
            }

            var user = await _accountService.GetUserByUsernameAsync(request.UserName);

            var confirmResponse = await _accountService.SendEmail(user.Email, "Email Confirmation");

            if (confirmResponse.HasError)
            {
                return BadRequest(confirmResponse);
            }

            return Ok(confirmResponse);
        }
        [HttpPost]
        public async Task<IActionResult> SignIn([FromBody] SignInDto request)
        {
            var result = await _accountService.SignInAsync(request);
    
            if (result.HasError)
            {
                return BadRequest(result);
            }
            return Ok(result);
        }
        [HttpGet]
        public async Task<IActionResult> EmailConfirm([FromQuery] string userId,[FromQuery] string token)
        {
            var result = await _accountService.EmailConfirm(userId, token);

            if (result.HasError)
            {
                return BadRequest(result);
            }

            return Ok(result);
        }


    }
}
