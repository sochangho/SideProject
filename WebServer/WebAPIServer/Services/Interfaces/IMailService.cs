using GameAPIServer.DTOs;
using GameAPIServer.Models;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GameAPIServer.Servicies.Interfaces;

public interface IMailService
{
    /// <summary>
    /// 유저의 메일 목록을 첨부 보상과 함께 조회한다.
    /// </summary>
    public Task<(ErrorCode, List<UserMailInfo>)> GetMailList(Int64 uid);
    /// <summary>
    /// 메일의 보상을 수령하고 받은 보상 목록을 반환한다.
    /// </summary>
    public Task<(ErrorCode, List<ReceivedReward>)> ReceiveMail(Int64 uid, int mailSeq);
    /// <summary>
    /// 메일과 첨부 보상을 삭제한다.
    /// </summary>
    public Task<ErrorCode> DeleteMail(Int64 uid, int mailSeq);
}
