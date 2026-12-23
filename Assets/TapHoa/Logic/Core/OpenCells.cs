namespace TapHoa.Logic.Core
{
    /// <summary>
    /// The cells a path search still has to look at: a binary heap with the lowest score on top. Of two equal
    /// scores the cell with the lower index comes first. Allocates only in the constructor.
    /// </summary>
    internal sealed class OpenCells
    {
        // A cell is added at most once from each of its four neighbours, and the start once.
        private const int MaxAddsPerCell = 4;

        private readonly int[] _cells;
        private readonly int[] _scores;
        private int _count;

        public OpenCells(int cellCount)
        {
            _cells = new int[cellCount * MaxAddsPerCell + 1];
            _scores = new int[_cells.Length];
        }

        public void Clear() => _count = 0;

        public void Add(int cell, int score)
        {
            int i = _count++;
            while (i > 0)
            {
                int parent = (i - 1) / 2;
                if (!IsBefore(cell, score, parent)) break;

                _cells[i] = _cells[parent];
                _scores[i] = _scores[parent];
                i = parent;
            }

            _cells[i] = cell;
            _scores[i] = score;
        }

        public bool TryTakeBest(out int cell)
        {
            cell = 0;
            if (_count == 0) return false;

            cell = _cells[0];
            _count--;
            SinkFromTop(_cells[_count], _scores[_count]);
            return true;
        }

        private void SinkFromTop(int cell, int score)
        {
            int i = 0;
            while (true)
            {
                int child = i * 2 + 1;
                if (child >= _count) break;

                if (child + 1 < _count && IsBefore(_cells[child + 1], _scores[child + 1], child)) child++;
                if (IsBefore(cell, score, child)) break;

                _cells[i] = _cells[child];
                _scores[i] = _scores[child];
                i = child;
            }

            _cells[i] = cell;
            _scores[i] = score;
        }

        private bool IsBefore(int cell, int score, int other) =>
            score < _scores[other] || (score == _scores[other] && cell < _cells[other]);
    }
}
