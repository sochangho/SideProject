using GameAPIServer.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GameAPIServer.Servicies.Interfaces;

public interface IItemService
{
    /// <summary>
    /// 가챠를 1회 실행해 보상을 지급하고 뽑힌 보상 목록을 반환한다.
    /// </summary>
    public Task<(ErrorCode, List<RewardData>)> ReceiveOneGacha(Int64 uid, int gachaKey);

    /// <summary>
    /// 보상 하나를 유저에게 지급한다.
    /// </summary>
    public Task<ErrorCode> ReceiveReward(Int64 uid, RewardData reward);
  

}
