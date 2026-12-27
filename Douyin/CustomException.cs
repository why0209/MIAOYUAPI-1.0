namespace WebApplicationAPI.LivingData
{
    /// <summary>
    /// 自定义错误返回类型
    /// </summary>
    public class DouyinDataException : Exception
    {
        public DouyinDataException() { }

        public DouyinDataException(string message)
            : base(message) { }

        public DouyinDataException(string message, Exception inner)
            : base(message, inner) { }
    }
}
