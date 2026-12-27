namespace WebApplicationAPI.LivingData
{
    /// <summary>
    /// 自定义错误返回类型
    /// </summary>
    public class LivingDataException : Exception
    {
        public LivingDataException() { }

        public LivingDataException(string message)
            : base(message) { }

        public LivingDataException(string message, Exception inner)
            : base(message, inner) { }
    }
}
