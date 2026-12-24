using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using GameAPIServer.Repository.Interfaces;
using GameAPIServer.Models;
using Common;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MySqlConnector;
using SqlKata.Execution;
using ZLogger;
using Common.Data;

namespace GameAPIServer.Repository;

public class MasterDb : IMasterDb
{
    
    readonly IOptions<DbConfig> _dbConfig;
    readonly ILogger<MasterDb> _logger;
    IDbConnection _dbConn;
    readonly SqlKata.Compilers.MySqlCompiler _compiler;
    readonly QueryFactory _queryFactory;
    readonly IMemoryDb _memoryDb;
    readonly IGameDb _gameDb;

    public VersionTable _version { get; set; }
    public List<AttendanceRewardData> _attendanceRewardList { get; set; }    
    public List<GachaRewardData> _gachaRewardList { get; set; }
    public List<ItemLevelData> _itemLevelList { get; set; }


    /// <summary>
    /// 생성자. 로거, DB 설정, Redis(MemoryDb), 게임 DB를 DI로 주입받고, 마스터 DB 연결을 연 뒤 SqlKata 쿼리 팩토리를 준비한다.
    /// </summary>
    public MasterDb(ILogger<MasterDb> logger, IOptions<DbConfig> dbConfig, IMemoryDb memoryDb, IGameDb gameDb)
    {
        _logger = logger;
        _dbConfig = dbConfig;

        Open();

        _compiler = new SqlKata.Compilers.MySqlCompiler();
        _queryFactory = new QueryFactory(_dbConn, _compiler);
        _memoryDb = memoryDb;
        _gameDb = gameDb;

    }

    /// <summary>
    /// 마스터 DB 연결을 닫는다.
    /// </summary>
    public void Dispose()
    {
        Close();
    }

    /// <summary>
    /// 마스터 데이터(버전, 출석 보상, 아이템 레벨, 가챠 보상)를 DB에서 읽어 메모리에 올리고, 유저 점수를 Redis 랭킹에 적재한다.
    /// 로드 중 예외가 발생하거나 데이터 검증에 실패하면 false를 반환한다.
    /// </summary>
    public async Task<bool> Load()
    {
        try
        {
            //_version = await _queryFactory.Query($"version").FirstOrDefaultAsync<VersionDAO>();
            
            _attendanceRewardList = (await _queryFactory.Query($"master_attendance_reward").GetAsync<AttendanceRewardData>()).ToList();
            
            _itemLevelList = (await _queryFactory.Query($"master_item_level").GetAsync<ItemLevelData>()).ToList();

            var gachaRewards = await _queryFactory.Query($"master_gacha_reward").GetAsync<GachaRewardInfo>();
            
            _gachaRewardList = new();
            
            foreach (var gachaRewardInfo in gachaRewards)
            {
                GachaRewardData gachaRewardData = new();
                gachaRewardData.gachaRewardInfo = gachaRewardInfo;
                gachaRewardData.gachaRewardList = (await _queryFactory.Query("master_gacha_reward_list")
                                                   .Where("gacha_reward_key", gachaRewardInfo.gacha_reward_key)
                                                   .GetAsync<RewardData>())
                                                   .ToList();
                _gachaRewardList.Add(gachaRewardData);
            }

            await LoadStaticTables();
            await LoadUserScore();

            _version = StaticDataManager.Instance.GetTableToList<VersionTable>()
                .OrderBy(x => x.Id)
                .LastOrDefault(); 




        }
        catch(Exception e)
        {
            Console.WriteLine(e);
            _logger.ZLogError(e,
                $"[MasterDb.Load] ErrorCode: {ErrorCode.MasterDB_Fail_LoadData}");
            return false;
        }

        if (!ValidateMasterData())
        {
            _logger.ZLogError($"[MasterDb.Load] ErrorCode: {ErrorCode.MasterDB_Fail_InvalidData}");
            return false;
        }

        return true;
    }

    /// <summary>
    /// 마스터 DB의 테이블별 로드 프로시저를 실행해 정적 테이블을 메모리에 캐싱한다.
    /// </summary>
    private Task LoadStaticTables()
    {
        if (_dbConn is not MySqlConnection connection)
            throw new InvalidOperationException("마스터 DB 연결이 MySqlConnection이 아닙니다.");

        return StaticDataManager.Instance.LoadAllTablesAsync(connection);
    }

    /// <summary>
    /// 게임 DB의 모든 유저 최고 점수를 읽어 Redis 랭킹(sorted set)에 등록한다.
    /// </summary>
    public async Task<ErrorCode> LoadUserScore()
    {
        var usersScore = await _gameDb.SelectAllUserScore();
        foreach (var userScore in usersScore)
        {
            await _memoryDb.SetUserScore(userScore.uid, userScore.total_bestscore);
        }

        return ErrorCode.None;
    }

    /// <summary>
    /// 필수 마스터 데이터(버전, 출석 보상, 가챠 보상)가 비어 있지 않은지 검증한다.
    /// </summary>
    bool ValidateMasterData()
    {
        if (_version == null || 
            _attendanceRewardList.Count == 0 ||
            _gachaRewardList.Count == 0)
        {
            return false;
        }

        return true;
    }

    /// <summary>
    /// 설정의 연결 문자열로 마스터 DB(MySQL) 연결을 연다.
    /// </summary>
    void Open()
    {
        _dbConn = new MySqlConnection(_dbConfig.Value.MasterDb);
        _dbConn.Open();
    }

    /// <summary>
    /// 마스터 DB 연결을 닫는다.
    /// </summary>
    void Close()
    {
        _dbConn.Close();
    }
}
