using System.Threading.Tasks;
using System;

namespace GameAPIServer.Servicies.Interfaces;

public interface IAuthService
{
    /// <summary>
    /// 계정을 생성하고 에러 코드와 생성된 유저 ID를 반환한다.
    /// </summary>
    public Task<(ErrorCode, Int64)> CreateAccount(string userID, string passWord);
        
    /// <summary>
    /// 아이디와 비밀번호를 검증하고 인증 토큰을 발급한다. 에러 코드, 유저 ID, 인증 토큰을 반환한다.
    /// </summary>
    public Task<(ErrorCode, Int64, string)> Login(string userID, string passWord);


}
