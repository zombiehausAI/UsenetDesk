namespace UsenetDesk.Core.Downloads {
    public enum DownloadState {
        Queued = 0,
        Downloading = 1,
        Verifying = 2,
        Unpacking = 3,
        Finishing = 4,
        Paused = 5,
        Completed = 6,
        Failed = 7,
    }
}
