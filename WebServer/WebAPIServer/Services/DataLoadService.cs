using GameAPIServer.DTOs;
using GameAPIServer.Servicies.Interfaces;
using System;
using System.Threading.Tasks;

namespace GameAPIServer.Servicies;

public class DataLoadService : IDataLoadService
{
    readonly IGameService _gameService;
    readonly IUserService _userService;
    readonly IItemService _itemService;
    readonly IMailService _mailService;
    readonly IAttendanceService _attendanceService;

    /// <summary>
    /// 생성자. 메일, 출석, 유저, 아이템, 게임 서비스를 DI로 주입받는다.
    /// </summary>
    public DataLoadService(IMailService mailService, IAttendanceService attendanceService, IUserService userService, IItemService itemService, IGameService gameService)
    {
        _mailService = mailService;
        _attendanceService = attendanceService;
        _userService = userService;
        _itemService = itemService;
        _gameService = gameService;
    }

    /// <summary>
    /// 게임 시작에 필요한 유저 데이터(재화 정보, 출석 정보)를 모아서 반환한다.
    /// 하나라도 조회에 실패하면 해당 에러 코드와 null을 반환한다.
    /// </summary>
    public async Task<(ErrorCode, DataLoadUserInfo)> LoadUserData(Int64 uid)
    {
        DataLoadUserInfo loadData = new();
                        
        (var errorCode, loadData.MoneyInfo) = await _userService.GetUserMoneyInfo(uid);
        if (errorCode != ErrorCode.None)
        {
            return (errorCode, null);
        }

        (errorCode, loadData.AttendanceInfo) = await _attendanceService.GetAttendanceInfo(uid);
        if (errorCode != ErrorCode.None)
        {
            return (errorCode, null);
        }

        return (ErrorCode.None, loadData);
    }


}
