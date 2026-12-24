using System;
using System.Collections.Generic;
using System.Data;
using System.Reflection;
using System.Threading.Tasks;
using GameAPIServer.Repository.Interfaces;
using GameAPIServer.Models;
using SqlKata.Execution;
using ZLogger;

namespace GameAPIServer.Repository;

public partial class GameDb : IGameDb
{
    /// <summary>
    /// 솔트를 생성해 비밀번호를 해싱한 뒤 account 테이블에 계정을 추가한다.
    /// 에러 코드와 새로 생성된 계정의 ID를 반환한다. 실패 시 ID는 0이다.
    /// </summary>
    public async Task<(ErrorCode, Int64)> CreateAccount(string userID, string pw)
    {
        try
        {
            var saltValue = Security.SaltString();
            var hashingPassword = Security.MakeHashingPassWord(saltValue, pw);

            var uid = await _queryFactory.Query("account")
                                .InsertGetIdAsync<Int64>(new
                                {
                                    user_id = userID,
                                    salt_value = saltValue,
                                    pw = hashingPassword,
                                    create_dt = DateTime.Now.ToString("yyyy/MM/dd HH:mm:ss"),
                                });

            _logger.ZLogDebug(
            $"[CreateAccount] email: {userID}, salt_value : {saltValue}, hashed_pw:{hashingPassword}");

            var errorCode =ErrorCode.None;
            if(uid <= 0)
            {
                errorCode = ErrorCode.CreateAccountFailInsert;
            }

            return (errorCode, uid);
        }
        catch (Exception ex)
        {
            _logger.ZLogError(
            $"[HiveDb.CreateAccount] ErrorCode: {ErrorCode.CreateAccountFailException}, {ex}");
            return (ErrorCode.CreateAccountFailException, 0);
        }
    }

    /// <summary>
    /// userID로 계정을 조회하고, 저장된 솔트로 해싱한 비밀번호가 일치하는지 검증한다.
    /// 성공하면 (None, player_id)를, 계정이 없거나 비밀번호가 다르면 해당 에러 코드와 0을 반환한다.
    /// </summary>
    public async Task<(ErrorCode, Int64)> VerifyUser(string userID, string pw)
    {
        try
        {
            var userInfo = await _queryFactory.Query("account")
                                    .Where("user_id", userID)
                                    .FirstOrDefaultAsync<Account>();

            if (userInfo is null)
            {
                return (ErrorCode.LoginFailUserNotExist, 0);
            }

            var hashingPassword = Security.MakeHashingPassWord(userInfo.salt_value, pw);
            if (userInfo.pw != hashingPassword)
            {
                return (ErrorCode.LoginFailPwNotMatch, 0);
            }

            return (ErrorCode.None, userInfo.player_id);
        }
        catch (Exception ex)
        {
            _logger.ZLogError(
            $"[HiveDb.VerifyUser] ErrorCode: {ErrorCode.LoginFailException}, {ex}");
            return (ErrorCode.LoginFailException, 0);
        }
    }
        

    /// <summary>
    /// 신규 유저의 재화 정보 초기 행을 user_money 테이블에 추가한다. 주어진 트랜잭션 안에서 실행된다.
    /// </summary>
    public async Task<int> InsertInitMoneyInfo(Int64 uid, IDbTransaction transaction)
    {
        return await _queryFactory.Query("user_money").InsertAsync(
             new
             {
                 uid = uid
             }, transaction);
    }

    /// <summary>
    /// 신규 유저의 출석 정보 초기 행을 user_attendance 테이블에 추가한다. 주어진 트랜잭션 안에서 실행된다.
    /// 가입 당일에도 출석할 수 있도록 최근 출석 일시를 어제로 넣는다.
    /// </summary>
    public async Task<int> InsertInitAttendance(Int64 uid, IDbTransaction transaction)
    {
        return await _queryFactory.Query("user_attendance").InsertAsync(
             new
             {
                 uid = uid,
                 recent_attendance_dt = DateTime.Now.AddDays(-1)
             }, transaction);
    }

    
    
}