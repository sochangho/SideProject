using GameAPIServer.Models; 
using GameAPIServer.DTOs;
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace GameAPIServer.Repository.Interfaces;

public interface IMemoryDb
{
    /// <summary>
    /// 로그인한 유저의 인증 정보(uid, 토큰)를 Redis에 저장한다.
    /// </summary>
    public Task<ErrorCode> RegistUserAsync(string token, Int64 uid);
    /// <summary>
    /// Redis의 인증 정보와 id, 토큰이 일치하는지 확인한다.
    /// </summary>
    public Task<ErrorCode> CheckUserAuthAsync(string id, string authToken);
    /// <summary>
    /// Redis에서 유저의 인증 정보를 조회한다.
    /// </summary>
    public Task<(bool, RdbAuthUserData)> GetUserAsync(string id);
    /// <summary>
    /// 유저 요청 락을 건다. 이미 락이 있으면 false를 반환한다.
    /// </summary>
    public Task<bool> LockUserReqAsync(string key);
    /// <summary>
    /// 유저 요청 락을 해제한다.
    /// </summary>
    public Task<bool> UnLockUserReqAsync(string key);
    /// <summary>
    /// 유저의 인증 정보를 Redis에서 삭제한다.
    /// </summary>
    public Task<ErrorCode> DelUserAuthAsync(Int64 uid);
    /// <summary>
    /// Redis 랭킹에 유저의 점수를 등록하거나 갱신한다.
    /// </summary>
    public  Task<ErrorCode> SetUserScore(Int64 uid, int score);
    /// <summary>
    /// 점수가 높은 순으로 상위 랭킹을 조회한다.
    /// </summary>
    public  Task<(ErrorCode, List<RankData>)> GetTopRanking();
    /// <summary>
    /// 유저의 등수(1부터 시작)를 조회한다.
    /// </summary>
    public Task<(ErrorCode, Int64)> GetUserRankAsync(Int64 uid);
}
