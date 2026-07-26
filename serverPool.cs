public class ServerPool{

private readonly List<Backend> _backends = new();
    private int _current = -1; // Start at -1 so the first increment returns 0

    public IReadOnlyList<Backend> Backends => _backends;

    public void AddBackend(Backend backend) => _backends.Add(backend);


public int NextIndex()
    {
        // Atomically increment and get the absolute mod value
        return Math.Abs(Interlocked.Increment(ref _current) % _backends.Count);
    }

    public Backend GetNextPeer()
    {
        int next = NextIndex();
        int l = _backends.Count + next;

        for (int i = next; i < l; i++)
        {
            int idx = i % _backends.Count;
            if (_backends[idx].IsAlive)
            {
                if (i != next)
                {
                    // Mark the current one atomically if we had to skip dead nodes
                    Interlocked.Exchange(ref _current, idx);
                }
                return _backends[idx];
            }
        }
        return null; // All backends are down
    }

}

