using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Excel
{
    public static class ExcelLoadHelper
    {   
        private static string[] _varialbleNames = new string[]
        {
            "byte",
            "sbyte",
            "bool",
            "short",
            "ushort",
            "int",
            "long",
            "float",
            "double",
            "string"
        };

        public static bool CheckVariable(string variableName)
        {            
           return _varialbleNames
                .Contains(variableName);
        }

    }
}
