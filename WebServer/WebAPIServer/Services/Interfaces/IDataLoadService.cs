using GameAPIServer.DTOs;
using System;
using System.Threading.Tasks;

namespace GameAPIServer.Servicies.Interfaces;

public interface IDataLoadService
{
    /// <summary>
    /// 게임 시작에 필요한 유저 데이터(재화 정보, 출석 정보)를 조회한다.
    /// </summary>
    public Task<(ErrorCode, DataLoadUserInfo)> LoadUserData(Int64 uid);
        
}
