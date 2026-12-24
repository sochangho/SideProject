namespace GameAPIServer.Repository;

public class MemoryDbKeyMaker
{
    const string loginUID = "UID_";
    const string userLockKey = "ULock_";

    /// <summary>
    /// 유저 인증 정보를 저장하는 Redis 키("UID_" + id)를 만든다.
    /// </summary>
    public static string MakeUIDKey(string id)
    {
        return loginUID + id;
    }

    /// <summary>
    /// 유저 요청 락에 쓰는 Redis 키("ULock_" + id)를 만든다.
    /// </summary>
    public static string MakeUserLockKey(string id)
    {
        return userLockKey + id;
    }
}