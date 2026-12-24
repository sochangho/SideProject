using GameAPIServer.DTOs;
using GameAPIServer.Models;
using System;
using System.Threading.Tasks;

namespace GameAPIServer.Servicies.Interfaces;

public interface IUserService
{    
    /// <summary>
    /// 유저의 재화 정보를 조회한다.
    /// </summary>
    public Task<(ErrorCode, GdbUserMoneyInfo)> GetUserMoneyInfo(Int64 uid);
    
    
}
