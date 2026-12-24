using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using GameAPIServer.Repository.Interfaces;
using GameAPIServer.Models;
using SqlKata.Execution;

namespace GameAPIServer.Repository;

public partial class GameDb : IGameDb
{
    /// <summary>
    /// 유저의 메일 중 만료되지 않은 메일을 mail_seq 순으로 조회한다.
    /// </summary>
    public async Task<IEnumerable<GdbMailboxInfo>> GetMailList(Int64 uid)
    {
        return await _queryFactory.Query("mailbox").Where("uid", uid)
                                                .Where("expire_dt", ">", DateTime.Now)
                                                .OrderBy("mail_seq")
                                                .GetAsync<GdbMailboxInfo>();
    }

    /// <summary>
    /// mail_seq로 메일 한 건을 조회한다. 없으면 null을 반환한다.
    /// </summary>
    public async Task<GdbMailboxInfo> GetMailInfo(int mailSeq)
    {
        return await _queryFactory.Query("mailbox").Where("mail_seq", mailSeq)
                                                .FirstOrDefaultAsync<GdbMailboxInfo>();
    }

    /// <summary>
    /// 메일에 첨부된 보상 목록을 조회한다.
    /// </summary>
    public async Task<IEnumerable<GdbMailboxRewardInfo>> GetMailRewardList(int mailSeq)
    {
        return await _queryFactory.Query("mailbox_reward").Where("mail_seq", mailSeq)
                                                .GetAsync<GdbMailboxRewardInfo>();
    }

    /// <summary>
    /// 메일을 수령 상태로 변경하고 수령 일시를 현재 시각으로 기록한다. 변경된 행 수를 반환한다.
    /// </summary>
    public async Task<int> UpdateReceiveMail(int mailSeq)
    {
        return await _queryFactory.Query("mailbox").Where("mail_seq", mailSeq)
                                                .UpdateAsync(new { receive_dt = DateTime.Now, receive_yn = true });
    }

    /// <summary>
    /// 메일을 삭제한다. 삭제된 행 수를 반환한다.
    /// </summary>
    public async Task<int> DeleteMail(int mailSeq)
    {
        return await _queryFactory.Query("mailbox").Where("mail_seq", mailSeq)
                                                .DeleteAsync();
    }

    /// <summary>
    /// 메일에 첨부된 보상을 모두 삭제한다. 삭제된 행 수를 반환한다.
    /// </summary>
    public async Task<int> DeleteMailReward(int mailSeq)
    {
        return await _queryFactory.Query("mailbox_reward").Where("mail_seq", mailSeq)
                                                        .DeleteAsync();
    }
}