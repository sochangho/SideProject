using System;
using System.Threading.Tasks;
using GameAPIServer.Repository.Interfaces;
using GameAPIServer.Models;
using SqlKata.Execution;

namespace GameAPIServer.Repository;

public partial class GameDb : IGameDb
{
    /// <summary>
    /// user_attendance 테이블에서 유저의 출석 정보를 조회한다. 없으면 null을 반환한다.
    /// </summary>
    public async Task<GdbAttendanceInfo> GetAttendanceById(Int64 uid)
    {
        return await _queryFactory.Query("user_attendance").Where("uid", uid)
                                                .FirstOrDefaultAsync<GdbAttendanceInfo>();
    }

    /// <summary>
    /// 오늘 아직 출석하지 않은 경우에만 누적 출석 횟수를 1 올리고 최근 출석 일시를 현재 시각으로 갱신한다.
    /// 변경된 행 수를 반환한다. (1: 출석 성공, 0: 오늘 이미 출석했거나 유저 없음)
    /// </summary>
    public async Task<int> CheckAttendanceById(Int64 uid)
    {
        return await _queryFactory.StatementAsync($"UPDATE user_attendance " +
                                                  $"SET attendance_cnt = attendance_cnt +1, " +
                                                      $"recent_attendance_dt = '{DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")}' " +
                                                  $"WHERE uid = {uid} AND " +
                                                      $"DATE(recent_attendance_dt) < '{DateTime.Today.ToString("yyyy-MM-dd")}';");
    }
}