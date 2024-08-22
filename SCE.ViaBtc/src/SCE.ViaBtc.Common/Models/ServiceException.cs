using System;

namespace SCE.ViaBtc.Common.Models
{
    [Serializable]
    public class ServiceException : Exception
    {
        public ServiceException()
        { }

        public ServiceException(string message)
            : base(message)
        { }

        public ServiceException(string message, Exception innerException)
            : base(message, innerException)
        { }
        public bool IsBusyException { get; set; }
        public bool IsNotValidTokenException { get; set; }
    }
}
