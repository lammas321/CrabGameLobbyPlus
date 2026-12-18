using System;
using System.Collections.Generic;

namespace LobbyPlus.Systems;

// Items are dequeued in a random order, can endlessly be dequeued, and the first and last items dequeued will never be the same (unless the length of items is 1), and will always return default if the length of items is 0
public class RandomEndlessQueue<T>(IEnumerable<T> items)
{
    private readonly Random _random = new();
    private readonly T[] _items = [.. items];
    private List<T> _queue = [.. items];
    private T _lastItem = default;

    public T Dequeue()
    {
        if (_items.Length == 0)
            return default;

        if (_items.Length == 1)
            return _items[0];

        bool isNewQueue = _queue.Count == 0;
        if (isNewQueue)
            _queue = [.. _items];

        int lastIndex = isNewQueue ? _queue.IndexOf(_lastItem) : _queue.Count;
        int index = _random.Next(isNewQueue ? _queue.Count - 1 : _queue.Count);
        if (index >= lastIndex)
            index++;

        _lastItem = _queue[index];
        _queue.RemoveAt(index);
        return _lastItem;
    }
}