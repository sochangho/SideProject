using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace CodeGenerator
{
    public class TableFormat
    {

        //{0} 클래스들
        public static string tableModelFormat =
@"using System;
using System.Collections.Generic;

namespace Common.Data
{{
    {0}
}}";

        //{0} 클래스 이름 (테이블 이름)
        //{1} 변수 (속성들) 
        public static string tableFormat =
@"
    public class {0}Table
    {{
        {1} 
    }}
";
        //{0} 변수
        //{1} 이름
        public static string attributeFormat =
@"public {0} {1} {{ get; set; }}";


    }
}
