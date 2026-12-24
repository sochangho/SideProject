using System;
using System.Collections.Generic;

namespace Common.Data
{
    
    public class Test1Table
    {
        public int Id { get; set; }
		public string Name { get; set; }
		public List<float> Values { get; set; }
		public float Value_1 { get; set; }
		public float Value_2 { get; set; }
		public float Value_3 { get; set; }
		public float Value_4 { get; set; }
		 
    }

	
    public class Test2Table
    {
        public int Id { get; set; }
		public string Name { get; set; }
		public float Value_1 { get; set; }
		public double Value_2 { get; set; }
		public long Value_3 { get; set; }
		public long Value_4 { get; set; }
		 
    }

	
    public class VersionTable
    {
        public int Id { get; set; }
		public string AppVersion { get; set; }
		public string MasterDataVersion { get; set; }
		 
    }

	
}