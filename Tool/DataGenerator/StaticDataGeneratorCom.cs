using System.Runtime.InteropServices;

namespace DataGenerator;

[ComVisible(true)]
[Guid("5A4B15AD-97DF-4B2D-BEC9-5C40504CF72B")]
[InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
public interface IStaticDataGeneratorCom
{
    int LoadDataCount([MarshalAs(UnmanagedType.BStr)] string excelDirectory);

    [return: MarshalAs(UnmanagedType.BStr)]
    string GetLoadedTableName(int index);

    [return: MarshalAs(UnmanagedType.BStr)]
    string GenerateDatabaseTable(
        [MarshalAs(UnmanagedType.BStr)] string tableName,
        [MarshalAs(UnmanagedType.BStr)] string connectionString);

    [return: MarshalAs(UnmanagedType.BStr)]
    string GenerateJsonTable(
        [MarshalAs(UnmanagedType.BStr)] string tableName,
        [MarshalAs(UnmanagedType.BStr)] string outputDirectory);
}

[ComVisible(true)]
[Guid("95D0574A-EE52-4A34-9FB8-B2573B9CF2A1")]
[ProgId("StartSideProject.StaticDataGenerator")]
[ClassInterface(ClassInterfaceType.None)]
public sealed class StaticDataGeneratorCom : IStaticDataGeneratorCom
{
    private readonly StaticDataGeneratorApi _api = new StaticDataGeneratorApi();

    public int LoadDataCount(string excelDirectory) => _api.LoadDataCount(excelDirectory);

    public string GetLoadedTableName(int index) => _api.GetLoadedTableName(index);

    public string GenerateDatabaseTable(string tableName, string connectionString) =>
        _api.GenerateDatabaseTable(tableName, connectionString);

    public string GenerateJsonTable(string tableName, string outputDirectory) =>
        _api.GenerateJsonTable(tableName, outputDirectory);
}
