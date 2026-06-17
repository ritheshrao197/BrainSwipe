using System.Collections.Generic;
using UnityEngine;
using BrainSwipe.Core;

namespace BrainSwipe.Managers
{
    /// <summary>
    /// Pools GameCard instances per GameType so the swipe path never calls
    /// Instantiate/Destroy - this is the primary fix for the "performance degradation"
    /// risk flagged in the Risk Register. Prewarm count should roughly match the
    /// visible-card window (current + next 2).
    /// </summary>
    public class GameCardPool : MonoBehaviour
    {
        [System.Serializable]
        public struct PoolConfig
        {
            public GameType Type;
            public GameCard Prefab;
            public int PrewarmCount;
        }

        [SerializeField] private List<PoolConfig> _poolConfigs;
        [SerializeField] private Transform _poolParent;

        private readonly Dictionary<GameType, Queue<GameCard>> _pools = new();
        private readonly Dictionary<GameType, GameCard> _prefabsByType = new();

        private void Awake()
        {
            foreach (var config in _poolConfigs)
            {
                _prefabsByType[config.Type] = config.Prefab;

                var queue = new Queue<GameCard>();
                for (int i = 0; i < config.PrewarmCount; i++)
                {
                    queue.Enqueue(CreateInstance(config.Prefab));
                }
                _pools[config.Type] = queue;
            }
        }

        private GameCard CreateInstance(GameCard prefab)
        {
            var instance = Instantiate(prefab, _poolParent);
            instance.gameObject.SetActive(false);
            return instance;
        }

        public GameCard Rent(GameType type)
        {
            if (_pools.TryGetValue(type, out var queue) && queue.Count > 0)
            {
                return queue.Dequeue();
            }

            // Pool exhausted - grow it, but this should be rare if prewarm counts are
            // tuned correctly. Logging it surfaces exhaustion in analytics rather than
            // letting it silently degrade frame time.
            Debug.LogWarning($"[GameCardPool] Pool exhausted for {type}, creating new instance.");
            return CreateInstance(_prefabsByType[type]);
        }

        public void Return(GameCard card)
        {
            card.ResetCard();
            card.gameObject.SetActive(false);
            card.transform.SetParent(_poolParent);
            _pools[card.Type].Enqueue(card);
        }
    }
}
