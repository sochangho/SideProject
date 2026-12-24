using GameAPIServer.Servicies.Interfaces;
using GameAPIServer.Models;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System;
using System.Threading.Tasks;
using ZLogger;
using GameAPIServer.Repository.Interfaces;

namespace GameAPIServer.Servicies;

public class AuthService : IAuthService
{
    readonly ILogger<AuthService> _logger;
    readonly IGameDb _gameDb;
    readonly IMemoryDb _memoryDb;
    string _hiveServerAPIAddress;

    /// <summary>
    /// 생성자. 로거, 설정, 게임 DB, Redis(MemoryDb)를 DI로 주입받는다.
    /// </summary>
    public AuthService(ILogger<AuthService> logger, IConfiguration configuration, IGameDb gameDb, IMemoryDb memoryDb)
    {
        _gameDb = gameDb;
        _logger = logger;
        _hiveServerAPIAddress = configuration.GetSection("HiveServerAddress").Value + "/verifytoken";
        _memoryDb = memoryDb;
    }

    /// <summary>
    /// 계정을 생성하고 에러 코드와 생성된 유저 ID를 반환한다.
    /// </summary>
    public async Task<(ErrorCode, Int64)> CreateAccount(string userID, string passWord)
    {
        var (result, uid) = await _gameDb.CreateAccount(userID, passWord);

        return (result, uid);
    }
    
    /// <summary>
    /// 아이디와 비밀번호를 검증한 뒤 인증 토큰을 발급해 Redis에 등록한다.
    /// 에러 코드, 유저 ID, 인증 토큰을 반환한다. 검증에 실패하면 유저 ID는 0, 토큰은 빈 문자열이다.
    /// </summary>
    public async Task<(ErrorCode, Int64, string)> Login(string userID, string passWord)
    {
        (var result, var uid) = await _gameDb.VerifyUser(userID, passWord);
        if (result != ErrorCode.None)
        {
            return (result, 0, "");
        }

        var token = Security.CreateAuthToken();
        result = await _memoryDb.RegistUserAsync(token, uid);

        return (result, uid, token);
    }

    

}
