using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

public class LRUCache<TKey>
{
    private readonly int _capacity;
    private readonly Dictionary<TKey, LinkedListNode<CacheItem>> _cache;
    private readonly LinkedList<CacheItem> _lruList;

    private class CacheItem
    {
        public TKey Key;
        public float LastAccessTime;
    }

    public LRUCache(int capacity)
    {
        _capacity = capacity;
        _cache = new Dictionary<TKey, LinkedListNode<CacheItem>>();
        _lruList = new LinkedList<CacheItem>();
    }

    public void Add(TKey key)
    {
        if (_cache.TryGetValue(key, out var node))
        {
            node.Value.LastAccessTime = UnityEngine.Time.time;
            _lruList.Remove(node);
            _lruList.AddFirst(node);
            return;
        }

        if (_cache.Count >= _capacity)
        {
            var last = _lruList.Last;
            _cache.Remove(last.Value.Key);
            _lruList.RemoveLast();
        }

        var newNode = new LinkedListNode<CacheItem>(new CacheItem
        {
            Key = key,
            LastAccessTime = UnityEngine.Time.time
        });

        _cache[key] = newNode;
        _lruList.AddFirst(newNode);
    }

    public void Touch(TKey key)
    {
        if (_cache.TryGetValue(key, out var node))
        {
            node.Value.LastAccessTime = UnityEngine.Time.time;
            _lruList.Remove(node);
            _lruList.AddFirst(node);
        }
    }

    public void Remove(TKey key)
    {
        if (_cache.TryGetValue(key, out var node))
        {
            _lruList.Remove(node);
            _cache.Remove(key);
        }
    }

    public IEnumerable<TKey> GetOldKeys(float thresholdTime)
    {
        var result = new List<TKey>();
        var current = _lruList.Last;

        while (current != null && current.Value.LastAccessTime < thresholdTime)
        {
            result.Add(current.Value.Key);
            current = current.Previous;
        }

        return result;
    }

    public void Clear()
    {
        _cache.Clear();
        _lruList.Clear();
    }
}