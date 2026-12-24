using Excel;

namespace DataGenerator;

public sealed class StaticTableData
{
    public StaticTableData(List<TableConfig> configs, List<Table> tables)
    {
        Configs = configs;
        Tables = tables;
        ConfigByName = configs.ToDictionary(config => config.TableName, StringComparer.OrdinalIgnoreCase);
    }

    public List<TableConfig> Configs { get; }
    public List<Table> Tables { get; }
    public Dictionary<string, TableConfig> ConfigByName { get; }
}

public static class StaticTableDataLoader
{
    public static StaticTableData LoadFromExcel(string excelPath)
    {
        if (!Directory.Exists(excelPath))
            throw new DirectoryNotFoundException($"Excel 폴더를 찾을 수 없습니다: {excelPath}");

        ExcelLoader.SetLoadPath(excelPath);
        var configs = ExcelLoader.LoadTableConfig();
        var tables = ExcelLoader.DataLoad();
        if (configs.Count == 0 || tables.Count == 0)
            throw new InvalidOperationException("로드할 데이터 행이 있는 엑셀 시트가 없습니다.");

        return new StaticTableData(configs, tables);
    }
}
