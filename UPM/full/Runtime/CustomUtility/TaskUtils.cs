using System.Threading;
using UnityEngine;

public static class TaskUtils
{

    public static void New(this CancellationTokenSource cts)
    {
        cts = new CancellationTokenSource();
    }

    public static void Kill(this CancellationTokenSource cts)
    {
        cts.Cancel();
        cts.Dispose();
    }

    public static CancellationToken GetNew(this CancellationTokenSource cts)
    {
        cts?.Kill();
        cts.New();
        return cts.Token;
    }
}
