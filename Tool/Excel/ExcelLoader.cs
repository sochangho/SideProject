using ClosedXML.Excel;
using System.Diagnostics;

namespace Excel
{
    public class ExcelLoader
    {
        private static string _loadPath = string.Empty;

        public static void SetLoadPath(string path)
        {
            _loadPath = path;
        }

        public static List<TableConfig> LoadTableConfig()
        {
            var tableConfigs = new List<TableConfig>();

            ForEachWorksheet(worksheet =>
            {
                var usedRange = worksheet.RangeUsed();
                if (usedRange is null || usedRange.RowCount() < 2)
                    return false;

                int firstColumn = usedRange.RangeAddress.FirstAddress.ColumnNumber;
                int lastColumn = usedRange.RangeAddress.LastAddress.ColumnNumber;

                var tableConfig = new TableConfig
                {
                    TableName = worksheet.Name,
                    AttributeConfigs = new List<AttributeConfig>()
                };

                for (int col = firstColumn; col <= lastColumn; col++)
                {

                    string columnName = worksheet.Cell(1, col).GetString();
                    if (columnName.StartsWith("#"))
                        continue;

                    string variableName = worksheet.Cell(2, col).GetString();

                    if (!ExcelLoadHelper.CheckVariable(variableName))
                    {
                        WriteColored($"Table Name : {worksheet.Name} , {variableName} is not vaild a varialble name"
                            , ConsoleColor.Red);
                        return false;
                    }

                    tableConfig.AttributeConfigs.Add(new AttributeConfig
                    {
                        Name = columnName,
                        Variable = variableName,
                    });
                }

                tableConfigs.Add(tableConfig);
                return true;
            });

            return tableConfigs;
        }

        public static List<Table> DataLoad()
        {
            var tables = new List<Table>();

            ForEachWorksheet(worksheet =>
            {
                var usedRange = worksheet.RangeUsed();
                if (usedRange is null || usedRange.RowCount() < 3)
                    return false;

                int firstColumn = usedRange.RangeAddress.FirstAddress.ColumnNumber;
                int lastColumn = usedRange.RangeAddress.LastAddress.ColumnNumber;
                int lastRow = usedRange.RangeAddress.LastAddress.RowNumber;

                var table = new Table
                {
                    TableName = worksheet.Name,
                    Rows = new List<Row>()
                };

                for (int row = 3; row <= lastRow; row++)
                {
                    var dataRow = new Row { Cells = new List<Cell>() };

                    for (int col = firstColumn; col <= lastColumn; col++)
                    {
                        string columnName = worksheet.Cell(1, col).GetString();
                        if (columnName.StartsWith("#"))
                            continue;

                        dataRow.Cells.Add(new Cell
                        {
                            Variable = worksheet.Cell(2, col).GetString(),
                            Name = columnName,
                            Value = worksheet.Cell(row, col).GetString()
                        });
                    }

                    table.Rows.Add(dataRow);
                }

                tables.Add(table);

                return true;
            });

            return tables;
        }

        private static void ForEachWorksheet(Func<IXLWorksheet,bool> func)
        {
            string folderPath = Path.GetFullPath(_loadPath /*@"..\..\..\Excel"*/);

            var files = Directory.EnumerateFiles(folderPath, "*.xlsx")
                .Where(path =>
                {
                    string fileName = Path.GetFileName(path);
                    return !fileName.Contains("~$")
                        && !fileName.Contains("복사본");
                });

            foreach (string filePath in files)
            {
                using var workbook = new XLWorkbook(filePath);

                foreach (var worksheet in workbook.Worksheets)
                {
                    if (!worksheet.Name.StartsWith("#"))
                    {
                        bool success = func(worksheet);

                        if (success)
                        {
                            Console.WriteLine($@"{folderPath}\{worksheet.Name} Load Success");
                        }
                        else
                        {
                            WriteColored($@"{folderPath}\{worksheet.Name} Load Fail" , ConsoleColor.Red);
                        }

                    }
                }
            }
        }


        static void WriteColored(string text, ConsoleColor color)
        {
            var originalColor = Console.ForegroundColor;
            Console.ForegroundColor = color;
            Console.Write(text);
            Console.ForegroundColor = originalColor;
            Console.WriteLine();
        }
    }
}
