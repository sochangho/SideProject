using GameAPIServer.Models;
using GameAPIServer.Repository.Interfaces;
using GameAPIServer.Servicies.Interfaces;
using Microsoft.Extensions.Logging;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ZLogger;

namespace GameAPIServer.Servicies;

public class ItemService : IItemService
{
    readonly ILogger<ItemService> _logger;
    readonly IGameDb _gameDb;
    readonly IMasterDb _masterDb;

    /// <summary>
    /// 생성자. 로거, 게임 DB, 마스터 DB를 DI로 주입받는다.
    /// </summary>
    public ItemService(ILogger<ItemService> logger, IGameDb gameDb, IMasterDb masterDb)
    {
        _logger = logger;
        _gameDb = gameDb;
        _masterDb = masterDb;
    }

           
  

    /// <summary>
    /// 가챠를 1회 실행한다. 가챠에 설정된 뽑기 횟수만큼 반복하며,
    /// 매번 타입별 확률(캐릭터, 스킨, 코스튬, 음식, 음식 기어)로 타입을 고른 뒤 그 타입의 보상 중 하나를 무작위로 뽑아 지급한다.
    /// 뽑힌 보상 목록을 반환한다.
    /// </summary>
    public async Task<(ErrorCode,List<RewardData>)> ReceiveOneGacha(Int64 uid, int gachaKey)
    {
        try
        {
            List<RewardData> rewardDatas = [];

            // 가챠 정보 가져오기
            var gacha = _masterDb._gachaRewardList.Find(item => item.gachaRewardInfo.gacha_reward_key == gachaKey);
            var gachaInfo = gacha.gachaRewardInfo;

            // 가챠 확률을 위한 총합
            var totalPercent = gachaInfo.char_prob_percent
                             + gachaInfo.skin_prob_percent 
                             + gachaInfo.costume_prob_percent 
                             + gachaInfo.food_prob_percent 
                             + gachaInfo.food_gear_prob_percent;

            // 가챠 확률
            int[] probs = { gachaInfo.char_prob_percent,
                            gachaInfo.skin_prob_percent,
                            gachaInfo.costume_prob_percent,
                            gachaInfo.food_prob_percent,
                            gachaInfo.food_gear_prob_percent };

            // 가챠 타입
            string[] types = { "char", "skin", "costume", "food", "food_gear" };

            // 가챠의 뽑기횟수만큼 반복
            for (int i = 0; i < gachaInfo.gacha_count; i++)
            {
                //숫자를 뽑고 확률 배열에 따라 타입 고르기
                var randomPoint = new Random().Next(1, totalPercent + 1);
                for (int j = 0; j < probs.Length; j++)
                {
                    if (randomPoint <= probs[j])
                    {
                        // 정해진 타입의 보상들 중 다시 랜덤 뽑기
                        var rewards = gacha.gachaRewardList.FindAll(item => item.reward_type == types[j]);
                        var randomIndex = new Random().Next(0, rewards.Count);
                        var reward = rewards[randomIndex];
                        // 보상 지급
                        var errorCode = await ReceiveReward(uid, reward);
                        if (errorCode != ErrorCode.None)
                        {
                            return (errorCode, null);
                        }
                        rewardDatas.Add(reward);
                        break;
                    }
                    randomPoint -= probs[j];
                }
            }
            
            return (ErrorCode.None, rewardDatas);
        }
        catch (Exception e)
        {
            _logger.ZLogError(e,
                $"[Item.ReceiveOneGacha] ErrorCode: {ErrorCode.GachaReceiveFailException}, Uid: {uid}, GachaKey: {gachaKey}");
            return (ErrorCode.GachaReceiveFailException, null);
        }
    }

    /// <summary>
    /// 보상 하나를 유저에게 지급한다. 현재는 "money" 타입(보석 증가)만 처리하며,
    /// 그 외 타입은 아무것도 지급하지 않고 None을 반환한다.
    /// </summary>
    public async Task<ErrorCode> ReceiveReward(Int64 uid, RewardData reward)
    {
        int rowCount;
        var errorCode = ErrorCode.None;
        try
        {
            switch (reward.reward_type)
            {
                case "money": //보석
                    rowCount = await _gameDb.UpdateUserjewelry(uid, reward.reward_qty);
                    if (rowCount != 1)
                    {
                        return ErrorCode.UserUpdateJewelryFailIncremnet;
                    }
                    break;                    
            }
            if(errorCode != ErrorCode.None)
            {
                return errorCode;
            }

            return errorCode;
        }
        catch (Exception e)
        {
            _logger.ZLogError(e,
                $"[GetReward] ErrorCode: {ErrorCode.GetRewardFailException}, Uid: {uid}");
            return ErrorCode.GetRewardFailException;
        }
    }
}
