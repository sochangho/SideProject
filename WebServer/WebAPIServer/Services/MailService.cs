using GameAPIServer.Models;
using GameAPIServer.DTOs;
using GameAPIServer.Repository.Interfaces;
using GameAPIServer.Servicies.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ZLogger;

namespace GameAPIServer.Servicies;

public class MailService : IMailService
{
    readonly ILogger<MailService> _logger;
    readonly IGameDb _gameDb;
    readonly IItemService _itemService;

    /// <summary>
    /// 생성자. 로거, 게임 DB, 아이템 서비스를 DI로 주입받는다.
    /// </summary>
    public MailService(ILogger<MailService> logger, IGameDb gameDb, IItemService itemService)
    {
        _logger = logger;
        _gameDb = gameDb;
        _itemService = itemService;
    }

    /// <summary>
    /// 유저의 만료되지 않은 메일 목록을 각 메일의 첨부 보상과 함께 조회한다.
    /// </summary>
    public async Task<(ErrorCode,List<UserMailInfo>)> GetMailList(Int64 uid)
    {
        try
        {
            List<UserMailInfo> userMailInfoList = new();
            
            var mailList = await _gameDb.GetMailList(uid);
            foreach (var mail in mailList)
            {
                UserMailInfo userMailInfo = new();
                userMailInfo.MailInfo = mail;
                userMailInfo.MailItems = await _gameDb.GetMailRewardList(mail.mail_seq);
                userMailInfoList.Add(userMailInfo);
            }

            return (ErrorCode.None, userMailInfoList);
        }
        catch (System.Exception e)
        {
            _logger.ZLogError(e,
                                   $"[Mail.GetMailList] ErrorCode: {ErrorCode.MailListFailException}, Uid: {uid}");
            return (ErrorCode.MailListFailException, null);
        }
    }

    /// <summary>
    /// 메일의 보상을 수령한다. 메일 존재 여부, 수령 여부, 소유권을 확인한 뒤 첨부 보상을 모두 지급하고 받은 보상 목록을 반환한다.
    /// </summary>
    public async Task<(ErrorCode,List<ReceivedReward>)> ReceiveMail(Int64 uid, int mailSeq)
    {
        try
        {
            //메일의 존재, 수령여부, 소유권 확인
            var mailInfo = await _gameDb.GetMailInfo(mailSeq);
            if(mailInfo == null)
            {
                return (ErrorCode.MailReceiveFailMailNotExist, null);
            }
            if (mailInfo.receive_yn == true)
            {
                return (ErrorCode.MailReceiveFailAlreadyReceived, null);
            }
            if(mailInfo.uid != uid)
            {
                return ((ErrorCode.MailReceiveFailNotMailOwner, null));
            }

            //메일 보상 확인
            var mailRewards = await _gameDb.GetMailRewardList(mailSeq);

            //메일 보상 수령
            return await ReceiveMailRewards(mailInfo.uid, mailSeq, mailRewards);
        }
        catch (Exception e)
        {
            _logger.ZLogError(e,
                   $"[Mail.ReceiveMail] ErrorCode: {ErrorCode.MailReceiveFailException}, Uid: {uid}, MailSeq: {mailSeq}");
            return (ErrorCode.MailReceiveFailException, null);
        }
    }

    /// <summary>
    /// 메일에 첨부된 보상을 하나씩 지급한 뒤 메일을 수령 상태로 변경한다.
    /// 가챠 보상이면 수량만큼 가챠를 돌리고, 일반 보상이면 바로 지급한다.
    /// </summary>
    async Task<(ErrorCode,List<ReceivedReward>)> ReceiveMailRewards(Int64 uid, int mailSeq, IEnumerable<RewardData> mailRewards)
    {
        try
        {
            List<ReceivedReward> totalRewards = new();

            //메일 보상 마다 반복 수령
            foreach (var reward in mailRewards)
            {
                // 가챠 보상일 경우
                if (reward.reward_type == "gacha")
                {
                    for (int i = 0; i < reward.reward_qty; i++)
                    {
                        var (errorCode, rewards) = await _itemService.ReceiveOneGacha(uid, reward.reward_key);
                        if (errorCode != ErrorCode.None)
                        {
                            return (errorCode, null);
                        }
                        totalRewards.Add(new ReceivedReward(reward.reward_key,rewards));
                    }
                }
                // 일반 보상일 경우
                else
                {
                    var errorCode = await _itemService.ReceiveReward(uid, reward);
                    if (errorCode != ErrorCode.None)
                    {
                        return (errorCode, null);
                    }
                    totalRewards.Add(new ReceivedReward(reward.reward_key,[reward]));
                }
            }

            //수령일자 및 수령여부 업데이트
            var rowCount = await _gameDb.UpdateReceiveMail(mailSeq);
            if (rowCount != 1)
            {
                return (ErrorCode.MailReceiveFailUpdateReceiveDt, null);
            }

            return (ErrorCode.None, totalRewards);
        }
        catch (Exception e)
        {
            _logger.ZLogError(e,
                $"[Mail.ReceiveMail] ErrorCode: {ErrorCode.MailReceiveRewardsFailException}, MailSeq: {mailSeq}");
            return (ErrorCode.MailReceiveRewardsFailException, null);
        }
    }

    /// <summary>
    /// 메일을 삭제한다. 메일 존재 여부와 소유권을 확인한 뒤 메일과 첨부 보상을 삭제한다.
    /// </summary>
    public async Task<ErrorCode> DeleteMail(Int64 uid, int mailSeq)
    {
        try
        {
            //메일의 존재, 소유권 확인
            var mailInfo = await _gameDb.GetMailInfo(mailSeq);
            if (mailInfo == null)
            {
                return ErrorCode.MailReceiveFailMailNotExist;
            }
            if (mailInfo.uid != uid)
            {
                return ErrorCode.MailReceiveFailNotMailOwner;
            }

            //메일 삭제
            var rowCount = await _gameDb.DeleteMail(mailSeq);
            if (rowCount != 1)
            {
                return ErrorCode.MailDeleteFailDeleteMail;
            }

            //메일 보상 삭제
            rowCount = await _gameDb.DeleteMailReward(mailSeq);
            if (rowCount < 1)
            {
                return ErrorCode.MailDeleteFailDeleteMailReward;
            }

            return ErrorCode.None;
        }
        catch (Exception e)
        {
            _logger.ZLogError(e,
                $"[Mail.DeleteMail] ErrorCode: {ErrorCode.MailDeleteFailException}, Uid: {uid}, MailSeq: {mailSeq}");
            return ErrorCode.MailDeleteFailException;
        }
    }
}
