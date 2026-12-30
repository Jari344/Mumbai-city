using System.Collections.Generic;
using Mumbai.Core;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace Mumbai.World
{
    /// <summary>
    /// Chunk-based modular world streamer. Never keeps distant districts active at once.
    /// Attempts Addressables chunk loading first when an Addressables catalog is built;
    /// cleanly falls back to procedural district assembly otherwise.
    /// </summary>
    public class WorldStreamer : MonoBehaviour
    {
        public static WorldStreamer Instance { get; private set; }

        private class ChunkState
        {
            public DistrictId id;
            public GameObject instance;
            public bool loaded;
            public bool usingAddressables;
            public AsyncOperationHandle<GameObject> handle;
        }

        private readonly Dictionary<DistrictId, ChunkState> _chunks = new Dictionary<DistrictId, ChunkState>();
        private Transform _focusTarget;
        private float _checkTimer;

        public int LoadedChunkCount
        {
            get
            {
                int c = 0;
                foreach (var kv in _chunks) if (kv.Value.loaded && kv.Value.instance != null && kv.Value.instance.activeSelf) c++;
                return c;
            }
        }

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        public void Initialize(Transform focusTarget)
        {
            _focusTarget = focusTarget;
            foreach (var d in WorldLayout.Districts)
                _chunks[d.id] = new ChunkState { id = d.id };

            UpdateChunksImmediate();
        }

        public void SetFocusTarget(Transform target) => _focusTarget = target;

        private void Update()
        {
            _checkTimer += Time.unscaledDeltaTime;
            if (_checkTimer < 0.75f) return;
            _checkTimer = 0f;
            UpdateChunksImmediate();
        }

        public void UpdateChunksImmediate()
        {
            if (_focusTarget == null) return;
            float loadRadius = QualitySettingsManager.Instance != null
                ? QualitySettingsManager.Instance.ActiveProfile.worldChunkRadius
                : 480f;
            float unloadRadius = loadRadius + 140f;
            Vector3 pos = _focusTarget.position;

            for (int i = 0; i < WorldLayout.Districts.Length; i++)
            {
                var info = WorldLayout.Districts[i];
                var state = _chunks[info.id];
                float dist = Vector3.Distance(pos, info.center) - info.radius * 0.5f;

                if (dist <= loadRadius)
                {
                    if (!state.loaded) LoadChunk(state);
                    else if (state.instance != null && !state.instance.activeSelf) state.instance.SetActive(true);
                }
                else if (dist > unloadRadius && state.loaded)
                {
                    // Always keep hero Marine Drive lightly cached, deactivate others to save draw calls/memory
                    if (info.id == DistrictId.MarineDrive && state.instance != null)
                        state.instance.SetActive(false);
                    else
                        UnloadChunk(state);
                }
            }
        }

        private void LoadChunk(ChunkState state)
        {
            state.loaded = true;
            // Procedural build guaranteed to succeed immediately without network or missing catalog
            // Note: Addressable prefab key convention is "MumbaiChunk_{DistrictId}" when baked via Editor tool.
            string key = $"MumbaiChunk_{state.id}";
            if (HasAddressableCatalog() && TryLoadAddressable(state, key))
                return;

            state.instance = MumbaiLandmarkBuilder.BuildDistrictChunk(state.id);
            state.instance.transform.SetParent(transform, false);
            state.usingAddressables = false;
        }

        private bool HasAddressableCatalog()
        {
            foreach (var loc in Addressables.ResourceLocators)
                if (loc != null) return true;
            return false;
        }

        private bool TryLoadAddressable(ChunkState state, string key)
        {
            var locHandle = Addressables.LoadResourceLocationsAsync(key, typeof(GameObject));
            locHandle.WaitForCompletion();
            bool exists = locHandle.Status == AsyncOperationStatus.Succeeded && locHandle.Result != null && locHandle.Result.Count > 0;
            Addressables.Release(locHandle);
            if (!exists) return false;

            state.usingAddressables = true;
            state.handle = Addressables.InstantiateAsync(key, transform);
            state.handle.Completed += op =>
            {
                if (op.Status == AsyncOperationStatus.Succeeded)
                    state.instance = op.Result;
                else
                {
                    state.usingAddressables = false;
                    state.instance = MumbaiLandmarkBuilder.BuildDistrictChunk(state.id);
                    state.instance.transform.SetParent(transform, false);
                }
            };
            return true;
        }

        private void UnloadChunk(ChunkState state)
        {
            if (state.instance != null)
            {
                if (state.usingAddressables) Addressables.ReleaseInstance(state.instance);
                else Destroy(state.instance);
                state.instance = null;
            }
            state.loaded = false;
            state.usingAddressables = false;
        }
    }
}
