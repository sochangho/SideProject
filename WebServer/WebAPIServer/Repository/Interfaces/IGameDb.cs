using GameAPIServer.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;

namespace GameAPIServer.Repository.Interfaces;

public interface IGameDb
{
    /// <summary>
    /// 계정을 생성하고 에러 코드와 생성된 계정 ID를 반환한다.
    /// </summary>
    public Task<(ErrorCode, Int64)> CreateAccount(string userID, string pw);

    /// <summary>
    /// 아이디와 비밀번호를 검증하고 에러 코드와 유저 ID를 반환한다.
    /// </summary>
    public Task<(ErrorCode, Int64)> VerifyUser(string userID, string pw);


    /// <summary>
    /// 신규 유저의 재화 정보 초기 행을 추가한다.
    /// </summary>
    public Task<int> InsertInitMoneyInfo(Int64 uid, IDbTransaction transaction);
    /// <summary>
    /// 신규 유저의 출석 정보 초기 행을 추가한다.
    /// </summary>
    public Task<int> InsertInitAttendance(Int64 uid, IDbTransaction transaction);
  
    
    /// <summary>
    /// 유저의 만료되지 않은 메일 목록을 조회한다.
    /// </summary>
    public Task<IEnumerable<GdbMailboxInfo>> GetMailList(Int64 uid);
    /// <summary>
    /// 메일 한 건을 조회한다.
    /// </summary>
    public Task<GdbMailboxInfo> GetMailInfo(int mailSeq);
    /// <summary>
    /// 메일에 첨부된 보상 목록을 조회한다.
    /// </summary>
    public Task<IEnumerable<GdbMailboxRewardInfo>> GetMailRewardList(int mailSeq);
    /// <summary>
    /// 메일을 삭제한다.
    /// </summary>
    public Task<int> DeleteMail(int mailSeq);
    /// <summary>
    /// 메일에 첨부된 보상을 삭제한다.
    /// </summary>
    public Task<int> DeleteMailReward(int mailSeq);
    /// <summary>
    /// 메일을 수령 상태로 변경한다.
    /// </summary>
    public Task<int> UpdateReceiveMail(int mailSeq);
    /// <summary>
    /// 유저의 대표 캐릭터를 변경한다.
    /// </summary>
    public Task<int> UpdateMainChar(Int64 uid, int charKey);

    /// <summary>
    /// 유저의 재화 정보를 조회한다.
    /// </summary>
    public Task<GdbUserMoneyInfo> GetUserMoneyById(Int64 uid);
    
    
    /// <summary>
    /// 모든 유저의 uid와 최고 점수를 조회한다.
    /// </summary>
    public Task<IEnumerable<RdbUserScoreData>> SelectAllUserScore();

    /// <summary>
    /// 유저의 출석 정보를 조회한다.
    /// </summary>
    public Task<GdbAttendanceInfo> GetAttendanceById(Int64 uid);
    /// <summary>
    /// 오늘 출석하지 않은 경우에만 출석 처리하고 변경된 행 수를 반환한다.
    /// </summary>
    public Task<int> CheckAttendanceById(Int64 uid);
    /// <summary>
    /// 유저의 보석을 rewardQty만큼 증가시킨다.
    /// </summary>
    public Task<int> UpdateUserjewelry(Int64 uid, int rewardQty);
    /// <summary>
    /// 트랜잭션 시작에 쓸 게임 DB 연결 객체를 반환한다.
    /// </summary>
    public IDbConnection GDbConnection();
}