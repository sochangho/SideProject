using System.Collections.Generic;
using System.Threading.Tasks;
using GameAPIServer.Models;
using Common.Data;

namespace GameAPIServer.Repository.Interfaces;

public interface IMasterDb
{
    public VersionTable _version { get; }
    public List<AttendanceRewardData> _attendanceRewardList { get; }    
    public List<GachaRewardData> _gachaRewardList { get; }
    public List<ItemLevelData> _itemLevelList { get; set; }

    /// <summary>
    /// 마스터 데이터를 DB에서 읽어 메모리에 올린다. 성공하면 true를 반환한다.
    /// </summary>
    public Task<bool> Load();
}
