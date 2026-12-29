namespace GameAPIServer.DTOs;

public class UserRankRequest : ErrorCode
{
    public long Uid { get; set; }
}


public class UserRankResponse : ErrorCode
{
    public long Rank { get; set; }
}
