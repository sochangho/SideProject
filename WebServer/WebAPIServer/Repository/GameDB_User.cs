using System;
using System.Collections.Generic;
using System.Data;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

using MySqlConnector;
using SqlKata.Execution;

using GameAPIServer.Repository.Interfaces;
using GameAPIServer.Models;


namespace GameAPIServer.Repository;

public partial class GameDb : IGameDb
{
    readonly ILogger<GameDb> _logger;
    readonly IOptions<DbConfig> _dbConfig;
    
    IDbConnection _dbConn;
    SqlKata.Compilers.MySqlCompiler _compiler;
    QueryFactory _queryFactory;

    /// <summary>
    /// 생성자. 로거와 DB 설정을 DI로 주입받고, 게임 DB 연결을 연 뒤 SqlKata 쿼리 팩토리를 준비한다.
    /// </summary>
    public GameDb(ILogger<GameDb> logger, IOptions<DbConfig> dbConfig)
    {
        _dbConfig = dbConfig;
        _logger = logger;

        Open();

        _compiler = new SqlKata.Compilers.MySqlCompiler();
        _queryFactory = new SqlKata.Execution.QueryFactory(_dbConn, _compiler);
    }

    /// <summary>
    /// 게임 DB 연결을 닫는다.
    /// </summary>
    public void Dispose()
    {
        Close();
    }


    /// <summary>
    /// user_money 테이블에서 유저의 재화 정보를 조회한다. 없으면 null을 반환한다.
    /// </summary>
    public async Task<GdbUserMoneyInfo> GetUserMoneyById(Int64 uid)
    {
        return await _queryFactory.Query("user_money").Where("uid", uid)
                                                .FirstOrDefaultAsync<GdbUserMoneyInfo>();
    }

    /// <summary>
    /// 유저의 보석(jewelry)을 rewardQty만큼 증가시킨다. 변경된 행 수를 반환한다.
    /// </summary>
    public async Task<int> UpdateUserjewelry(Int64 uid, int rewardQty)
    {
        return await _queryFactory.Query("user_money").Where("uid", uid)
                                                .IncrementAsync("jewelry", rewardQty);
    }

    /// <summary>
    /// 모든 유저의 uid와 최고 점수(total_bestscore)를 조회한다. 서버 시작 시 랭킹을 Redis에 올리는 데 쓰인다.
    /// </summary>
    public async Task<IEnumerable<RdbUserScoreData>> SelectAllUserScore()
    {
        return await _queryFactory.Query("user").Select("uid", "total_bestscore").GetAsync<RdbUserScoreData>();
    }

    /// <summary>
    /// 유저의 대표 캐릭터를 charKey로 변경한다. 변경된 행 수를 반환한다.
    /// </summary>
    public async Task<int> UpdateMainChar(Int64 uid, int charKey)
    {
        return await _queryFactory.Query("user").Where("uid", uid).UpdateAsync(new
        {
            main_char_key = charKey,
        });
    }

    /// <summary>
    /// 게임 DB 연결 객체를 반환한다. 서비스 계층에서 트랜잭션을 시작할 때 사용한다.
    /// </summary>
    public IDbConnection GDbConnection()
    {
        return _queryFactory.Connection;
    }

    /// <summary>
    /// 설정의 연결 문자열로 게임 DB(MySQL) 연결을 연다.
    /// </summary>
    void Open()
    {
        _dbConn = new MySqlConnection(_dbConfig.Value.GameDb);

        _dbConn.Open();
    }

    /// <summary>
    /// 게임 DB 연결을 닫는다.
    /// </summary>
    void Close()
    {
        _dbConn.Close();
    }
}

public class DbConfig
{
    public string MasterDb { get; set; }
    public string GameDb { get; set; }
    public string Redis { get; set; }
}