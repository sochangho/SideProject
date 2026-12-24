using System;
using System.Threading.Tasks;

namespace GameAPIServer.Servicies.Interfaces;

public interface IGameService
{
    /// <summary>
    /// 신규 유저의 기본 게임 데이터(재화, 출석 정보)를 생성한다.
    /// </summary>
    public Task<ErrorCode> InitNewUserGameData(Int64 uid);
   
}
 