using Excel;
using System;
using System.Linq;
using System.Collections;
using System.Collections.Generic;
using DocumentFormat.OpenXml.Bibliography;
using System.Xml.Linq;
using System.Reflection.Metadata.Ecma335;
using DocumentFormat.OpenXml.Wordprocessing;

namespace CodeGenerator
{
    internal class Program
    {
        static void Main(string[] args)
        {
            string path = string.Empty;

            if (args.Length > 0)
                path = args[0];
            else
                path = @"..\..\..\Excel";
            

            ExcelLoader.SetLoadPath(path);

            List<TableConfig> tableConfigs 
                = ExcelLoader.LoadTableConfig();

            string tablesFormat = string.Empty; 

            foreach(var tableConf in tableConfigs)
            {
                 tablesFormat += $"{GenerateTableString(tableConf)}\n\t";
            }

            string fileFormat = string.Format(TableFormat.tableModelFormat,tablesFormat);
            
            File.WriteAllText("TableModel.cs", fileFormat);

            if (Environment.UserInteractive && !Console.IsInputRedirected)
            {
                Console.WriteLine("종료하려면 아무 키나 누르세요.");
                Console.ReadKey();
            }
        }

        public static string GenerateTableString(TableConfig tableConfig)
        {
             
            Dictionary<(string,string),int> attributes = new Dictionary<(string, string), int> ();

            foreach(var attributeConfig in tableConfig.AttributeConfigs)
            {
                var key = (attributeConfig.Variable, attributeConfig.Name);

                if (!attributes.ContainsKey(key))
                {
                    attributes[key] = 0;
                }

                attributes[key]++;                
            }

            string attFormat = string.Empty;

//같은 변수 한개
            ParseAttribute(attributes, ref attFormat);  
//같은 변수 여러개 한번에 처리
            ParseAttributeList(attributes, ref attFormat);
        
            return string.Format(TableFormat.tableFormat, tableConfig.TableName, attFormat); ;  
        }   

        public static void ParseAttribute(Dictionary<(string, string), int> datas , ref string format)
        {             
            //같은 변수 한개
            List<(string, string)> attList
                = datas.Where(x => x.Value == 1).Select(x => x.Key).ToList();

            foreach (var att in attList)
            {
                format += $"{string.Format(TableFormat.attributeFormat, att.Item1, att.Item2)}\n\t\t";
            }

        }


        public static void ParseAttributeList(Dictionary<(string, string), int> dataDic, ref string format)
        {
            
            var datas = dataDic.Where(x => x.Value > 1);

            if (!datas.Any())
                return;

            foreach (var data in datas)
            {
                var att = data.Key;
                var count = data.Value;

                string listVariable = $"List<{att.Item1}>";
                string listName = $"{att.Item2}s";

                format += $"{string.Format(TableFormat.attributeFormat,listVariable, listName)}\n\t\t";

                for(int i = 0; i < count; i++)
                {
                    string varialble = att.Item1;
                    string name = $"{att.Item2}_{i + 1}";

                    format += $"{string.Format(TableFormat.attributeFormat, varialble, name)}\n\t\t";
                }  
            }
        }



    }
}
