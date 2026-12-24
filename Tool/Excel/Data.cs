namespace Excel
{
    public struct Table
    {
        public string TableName { get; set; }
        public List<Row> Rows { get; set; }
    }

    public struct Row
    {
        public List<Cell> Cells { get; set; }
    }

    public struct Cell
    {
        public string Variable { get; set; }
        public string Name { get; set; }
        public string Value { get; set; }
    }
}
