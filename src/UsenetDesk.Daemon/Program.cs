using UsenetDesk.Core.Paths;
using UsenetDesk.Daemon.Hosting;

var folder = UserFolder.Default();
folder.EnsureCreated();

using var instance = SingleInstanceLock.TryAcquire(folder.LockFile);
if (instance is null) {
    Console.Error.WriteLine("usenetdeskd is already running for this user.");
    return 0;
}

// We hold the lock, so any socket file left here is stale from a crash.
File.Delete(folder.SocketFile);

var app = DaemonHost.Build(folder, args);
await DaemonHost.PrepareAsync(app, CancellationToken.None);
await app.RunAsync();
return 0;
