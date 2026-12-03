namespace Topor.Audio.Infra
{
    /// <summary>Round-robin cursor. Pure and allocation-free so it is cheap to unit test.</summary>
    public struct PoolCursor
    {
        private int _index;

        public int Next(int count)
        {
            if (count <= 0) return -1;
            int current = _index;
            _index = (_index + 1) % count;
            return current;
        }
    }
}
