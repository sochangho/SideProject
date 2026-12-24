using System.Threading.Tasks;
using GameAPIServer.Servicies.Interfaces;
using GameAPIServer.DTOs;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using System;


namespace GameAPIServer.Controllers;

[ApiController]
[Route("[controller]")]
public class CreateAccountController : ControllerBase
{
    readonly ILogger<CreateAccountController> _logger;
    readonly IAuthService _authService;
    readonly IGameService _gameService;

    /// <summary>
    /// 생성자. 로거, 인증 서비스, 게임 서비스를 DI로 주입받는다.
    /// </summary>
    public CreateAccountController(ILogger<CreateAccountController> logger, IAuthService authService, IGameService gameService)
    {
        _logger = logger;
        _authService = authService;
        _gameService = gameService;
    }

    /// <summary>
    /// 계정 생성 API
    /// 계정을 생성하고, 신규 유저의 기본 게임 데이터를 초기화합니다.
    /// </summary>
    [HttpPost]
    public async Task<CreateHiveAccountResponse> Create([FromBody]CreateHiveAccountRequest request)
    {
        CreateHiveAccountResponse response = new();
        Int64 uid = 0;

        (response.Result, uid) = await _authService.CreateAccount(request.UserID, request.Password);


        if (response.Result != ErrorCode.None)
        {
            response.Result = await _gameService.InitNewUserGameData(uid);
        }


        return response;
    }

    

    
}

