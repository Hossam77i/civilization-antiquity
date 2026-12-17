#if !NET6_0_OR_GREATER
using System;
using System.Collections.Generic;

namespace System.Collections.Generic
{
    /// <summary>
    /// Binary min-heap priority queue polyfill for .NET Standard 2.1 in Unity 2022.3 LTS.
    /// In .NET 6+, the BCL System.Collections.Generic.PriorityQueue is used automatically.
    /// </summary>
    public sealed class PriorityQueue<TElement, TPriority>
    {
        private readonly List<(TElement Element, TPriority Priority)> _heap = new List<(TElement Element, TPriority Priority)>();
        private readonly IComparer<TPriority> _comparer;

        public int Count => _heap.Count;

        public PriorityQueue() : this(Comparer<TPriority>.Default) { }

        public PriorityQueue(IComparer<TPriority> comparer)
        {
            _comparer = comparer ?? Comparer<TPriority>.Default;
        }

        public void Enqueue(TElement element, TPriority priority)
        {
            _heap.Add((element, priority));
            int childIndex = _heap.Count - 1;
            while (childIndex > 0)
            {
                int parentIndex = (childIndex - 1) / 2;
                if (_comparer.Compare(_heap[childIndex].Priority, _heap[parentIndex].Priority) >= 0)
                    break;

                var tmp = _heap[childIndex];
                _heap[childIndex] = _heap[parentIndex];
                _heap[parentIndex] = tmp;
                childIndex = parentIndex;
            }
        }

        public TElement Dequeue()
        {
            if (_heap.Count == 0)
                throw new InvalidOperationException("The queue is empty.");

            TElement result = _heap[0].Element;
            int lastIndex = _heap.Count - 1;
            _heap[0] = _heap[lastIndex];
            _heap.RemoveAt(lastIndex);

            int parentIndex = 0;
            int count = _heap.Count;
            while (true)
            {
                int leftChild = 2 * parentIndex + 1;
                if (leftChild >= count) break;
                int rightChild = leftChild + 1;
                int bestChild = leftChild;
                if (rightChild < count && _comparer.Compare(_heap[rightChild].Priority, _heap[leftChild].Priority) < 0)
                    bestChild = rightChild;

                if (_comparer.Compare(_heap[parentIndex].Priority, _heap[bestChild].Priority) <= 0)
                    break;

                var tmp = _heap[parentIndex];
                _heap[parentIndex] = _heap[bestChild];
                _heap[bestChild] = tmp;
                parentIndex = bestChild;
            }

            return result;
        }

        public void Clear()
        {
            _heap.Clear();
        }
    }
}
#endif
