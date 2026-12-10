using System;
using CycloneGames.Logging;
using UnityEngine;
using UnityEngine.SceneManagement;
using VContainer;
using VContainer.Unity;

namespace RhythmPulse.Misc
{
    /// <summary>
    /// Single owner of the "which container should inject this runtime-created object" decision.
    /// <para>
    /// Scene scopes are children of <see cref="ProjectSharedLifetimeScope"/> and hold the scene-local
    /// registrations (timeline, gameplay manager, ...). Objects created at runtime must be injected from
    /// the scene scope when one is loaded, and from the project scope otherwise. The lookup is cached per
    /// scene identity because <c>FindObjectsByType</c> is far too expensive to run per spawned object.
    /// </para>
    /// <para>
    /// Kept separate from the spawner so that everything that creates objects outside the spawner path
    /// (the UI framework instantiates windows itself) uses the exact same rule.
    /// </para>
    /// </summary>
    public sealed class SceneScopeResolver : IDisposable
    {

        private static readonly LogChannel Log = RPLog.Channel;

        private readonly IObjectResolver _projectResolver;
        private LifetimeScope _cachedScope;
        private IObjectResolver _cachedResolver;
        private UnityEngine.SceneManagement.Scene _cachedScene;
        private bool _fallbackCached;
        private bool _subscribed;
        private bool _disposed;

        public SceneScopeResolver(IObjectResolver projectResolver)
        {
            _projectResolver = projectResolver ??
                throw new ArgumentNullException(nameof(projectResolver));

            SceneManager.sceneUnloaded -= OnSceneUnloaded;
            SceneManager.sceneUnloaded += OnSceneUnloaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            _subscribed = true;
        }

        /// <summary>
        /// The resolver to inject with: the loaded scene scope when available, otherwise the project scope.
        /// </summary>
        public IObjectResolver Resolve()
        {
            ThrowIfDisposed();

            // A previous lookup proved there is no scene scope; scene events invalidate this result.
            if (_fallbackCached)
            {
                return _projectResolver;
            }

            if (IsCachedScopeAlive())
            {
                return _cachedResolver;
            }

            ClearCache();

            LifetimeScope[] allScopes = UnityEngine.Object.FindObjectsByType<LifetimeScope>(
                FindObjectsInactive.Exclude);

            for (int i = 0; i < allScopes.Length; i++)
            {
                LifetimeScope scope = allScopes[i];

                // Container may not be built yet, or the scope may belong to a scene that is unloading.
                if (scope.Container == null || !scope.gameObject.scene.isLoaded)
                {
                    continue;
                }

                // Root and project scopes are the fallback, never the target.
                if (scope.IsRoot || scope is ProjectSharedLifetimeScope)
                {
                    continue;
                }

                // Only a direct child of the project scope is a scene scope; ignore nested/unrelated scopes.
                if (scope.Parent is ProjectSharedLifetimeScope)
                {
                    _cachedScope = scope;
                    _cachedResolver = scope.Container;
                    // Snapshot the Scene value, not its transient handle: Unity may recycle handles
                    // after unload/reload, which would make a stale scope appear alive.
                    _cachedScene = scope.gameObject.scene;
                    return _cachedResolver;
                }
            }

            // Remember the fallback so we do not rescan the whole scene for every spawned object.
            _fallbackCached = true;
            return _projectResolver;
        }

        /// <summary>
        /// Injects dependencies into an already created object using <see cref="Resolve"/>.
        /// </summary>
        public void Inject(object instance)
        {
            ThrowIfDisposed();

            // A destroyed Unity object is not `== null` when the reference is typed as System.Object.
            if (instance == null ||
                (instance is UnityEngine.Object unityObject && unityObject == null))
            {
                return;
            }

            IObjectResolver resolver = Resolve();
            if (resolver == null)
            {
                Log.Warning($"No resolver available; skipped injection for {instance.GetType().Name}.");
                return;
            }

            resolver.Inject(instance);
        }

        private bool IsCachedScopeAlive()
        {
            if (_cachedResolver == null ||
                _cachedScope == null ||
                _cachedScope.Container == null)
            {
                return false;
            }

            UnityEngine.SceneManagement.Scene currentScene = _cachedScope.gameObject.scene;
            return currentScene.isLoaded && IsSameScene(currentScene, _cachedScene);
        }

        private static bool IsSameScene(UnityEngine.SceneManagement.Scene left,
            UnityEngine.SceneManagement.Scene right)
        {
            // Scene.handle is an internal, recyclable id; compare stable metadata instead.
            return string.Equals(left.name, right.name, StringComparison.Ordinal) &&
                   string.Equals(left.path, right.path, StringComparison.Ordinal);
        }

        private void ClearCache()
        {
            _cachedScope = null;
            _cachedResolver = null;
            _cachedScene = default;
            _fallbackCached = false;
        }

        private void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, LoadSceneMode mode)
        {
            if (_disposed)
            {
                return;
            }

            // A newly loaded scene may introduce the scene scope; retry the lookup once.
            _fallbackCached = false;
        }

        private void OnSceneUnloaded(UnityEngine.SceneManagement.Scene scene)
        {
            if (_disposed)
            {
                return;
            }

            // The scope object may already be destroyed here, so compare against the snapshot.
            if (_cachedResolver != null && IsSameScene(_cachedScene, scene))
            {
                ClearCache();
                return;
            }

            // Any unload can remove the only eligible scope behind a fallback result.
            _fallbackCached = false;
        }

        private void ThrowIfDisposed()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(SceneScopeResolver));
            }
        }

        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;

            if (_subscribed)
            {
                SceneManager.sceneUnloaded -= OnSceneUnloaded;
                SceneManager.sceneLoaded -= OnSceneLoaded;
                _subscribed = false;
            }

            ClearCache();
        }
    }
}
