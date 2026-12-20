using DocQueue;

using var queue = new DocumentProcessingQueue(async doc =>
{
    Console.WriteLine($"[work] processing {doc.Id} ({doc.FileName})");
    await Task.Delay(300);
    if (doc.Id == 2)
    {
        throw new InvalidOperationException("Corrupt TIFF header");
    }
});

queue.DocumentStarted += (_, e) =>
    Console.WriteLine($"[started] doc={e.DocumentId} at={e.Timestamp:O}");
queue.DocumentCompleted += (_, e) =>
    Console.WriteLine($"[completed] doc={e.DocumentId} at={e.Timestamp:O}");

await queue.StartAsync();

for (var i = 1; i <= 6; i++)
{
    queue.Enqueue(new Document(i, $"scan-{i}.pdf"));
}

await Task.Delay(1200);
queue.Stop();
