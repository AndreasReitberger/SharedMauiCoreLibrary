namespace AndreasReitberger.Shared.Core.Licensing.Interfaces
{
    public interface ILicenseQueryResult
    {
        #region Properties
        /// <summary>
        /// True if the request / check succeeded
        /// </summary>
        public bool Success { get; set; }
        /// <summary>
        /// True if the license is valid. If the server didn't respond, this is the last known state of the license.
        /// </summary>
        public bool Valid { get; set; }
        /// <summary>
        /// False if there was no usable answer, for example because the device is offline
        /// </summary>
        public bool ServerResponded { get; set; }
        public DateTimeOffset TimeStamp { get; set; }
        public string Message { get; set; }
        #endregion
    }
}
