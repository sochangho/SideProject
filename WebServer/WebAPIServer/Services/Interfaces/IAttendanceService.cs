using GameAPIServer.DTOs;
using GameAPIServer.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GameAPIServer.Servicies.Interfaces;

public interface IAttendanceService
{
    /// <summary>
    /// 유저의 출석 정보를 조회한다.
    /// </summary>
    public Task<(ErrorCode, GdbAttendanceInfo)> GetAttendanceInfo(Int64 uid);
    /// <summary>
    /// 출석 체크를 하고 출석 보상을 지급한 뒤 받은 보상 목록을 반환한다.
    /// </summary>
    public Task<(ErrorCode, List<ReceivedReward>)> CheckAttendanceAndReceiveRewards(Int64 uid);
}
