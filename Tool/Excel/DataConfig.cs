namespace Excel
{
    public struct TableConfig
    {
        public string TableName { get; set; }
        public List<AttributeConfig> AttributeConfigs { get; set; }
    }

    public struct AttributeConfig
    {
        public string Variable { get; set; }
        public string Name { get; set; }
    }
}
