using System.Collections.Concurrent;
using DocQueue;
using Xunit;

public sealed class DocumentProcessingQueueTests
{
    [Fact]
    public async Task Enforces_Max_Concurrency_Of_Three_And_Fifo_Start_Order()
    {
        var active = 0;
        var peak = 0;
        var startOrder = new ConcurrentQueue<int>();
        var completed = 0;
        var allDone = new TaskCompletionSource();

        using var queue = new DocumentProcessingQueue(async doc =>
        {
            var now = Interlocked.Increment(ref active);
            int snapshot;
            while (now > (snapshot = Volatile.Read(ref peak)) &&
                   Interlocked.CompareExchange(ref peak, now, snapshot) != snapshot) { }

            await Task.Delay(60);
            Interlocked.Decrement(ref active);
        });

        queue.DocumentStarted += (_, e) => startOrder.Enqueue(e.DocumentId);
        queue.DocumentCompleted += (_, _) =>
        {
            if (Interlocked.Increment(ref completed) == 7)
            {
                allDone.TrySetResult();
            }
        };

        for (var i = 1; i <= 7; i++)
        {
            queue.Enqueue(new Document(i, $"doc-{i}.pdf"));
        }

        await queue.StartAsync();
        await allDone.Task.WaitAsync(TimeSpan.FromSeconds(5));
        queue.Stop();

        Assert.True(peak <= 3, $"Expected peak concurrency <= 3, got {peak}");
        Assert.Equal(new[] { 1, 2, 3, 4, 5, 6, 7 }, startOrder.ToArray());
    }

    [Fact]
    public async Task Failure_On_One_Document_Does_Not_Stop_Remaining_Items()
    {
        var completed = new ConcurrentBag<int>();
        var done = new TaskCompletionSource();

        using var queue = new DocumentProcessingQueue(async doc =>
        {
            await Task.Yield();
            if (doc.Id == 2)
            {
                throw new InvalidOperationException("Simulated failure");
            }
        });

        queue.DocumentCompleted += (_, e) =>
        {
            completed.Add(e.DocumentId);
            if (completed.Count == 3)
            {
                done.TrySetResult();
            }
        };

        await queue.StartAsync();
        queue.Enqueue(new Document(1, "a.pdf"));
        queue.Enqueue(new Document(2, "bad.pdf"));
        queue.Enqueue(new Document(3, "c.pdf"));

        await done.Task.WaitAsync(TimeSpan.FromSeconds(5));
        queue.Stop();

        Assert.Equal(new[] { 1, 2, 3 }, completed.OrderBy(x => x).ToArray());
    }
}
