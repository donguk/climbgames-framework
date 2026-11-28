using System.Collections.Generic;
using System.IO;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;
using UnityEngine.ResourceManagement.ResourceLocations;

namespace ClimbGames
{
    public static class AssetManager
    {
        public static string UpdateCatalogPath { get; private set; }

        public static async UniTask Initialize()
        {
            // settings.json 로드 및 cache catalog 확인
            await Addressables.InitializeAsync();
        }

        private static string TransformInternalId(IResourceLocation location)
        {
            string internalId = location.InternalId;
            if (internalId.StartsWith("http://") || internalId.StartsWith("https://"))
            {
                if (internalId.EndsWith(".hash")) // hash 파일 url 로 부터 bin, json 파일 url 생성
                {
                    string catalogPath = UpdateCatalogPath.Trim();
                    if (catalogPath.EndsWith(".json") || catalogPath.EndsWith(".bin"))
                    {
                        var uri = new System.Uri(catalogPath);
                        string newAbsolutePath = Path.ChangeExtension(uri.AbsolutePath, ".hash");

                        var uriBuilder = new System.UriBuilder(uri)
                        {
                            Path = newAbsolutePath
                        };
                        catalogPath = uriBuilder.Uri.AbsoluteUri;
                    }

                    Debug.Log($"[AssetManager] TransformInternalId: {catalogPath}");
                    return catalogPath;
                }
            }
            return internalId;
        }

        public static async UniTask<CatalogUpdateInfo> CheckForCatalogUpdates(string catalogPath)
        {
            UpdateCatalogPath = catalogPath;

            Addressables.InternalIdTransformFunc += TransformInternalId;
            CatalogUpdateInfo updateInfo = new CatalogUpdateInfo();

            var asyncHandle = Addressables.CheckForCatalogUpdates(false);
            await asyncHandle;

            if (asyncHandle.Status == AsyncOperationStatus.Succeeded)
            {
                var locators = asyncHandle.Result;
                if (locators != null && locators.Count > 0)
                {
                    // 카탈로그 업데이트
                    await Addressables.UpdateCatalogs(locators);

                    long sizeBytes = await GetDownloadSizeAsync();
                    float sizeMB = sizeBytes / (1024f * 1024f);

                    updateInfo.downloadSize = sizeMB;
                }
                updateInfo.locators = locators;
            }

            Addressables.Release(asyncHandle);
            Addressables.InternalIdTransformFunc -= TransformInternalId;
            return updateInfo;
        }

        public static async UniTask<long> GetDownloadSizeAsync()
        {
            HashSet<object> keys = new HashSet<object>();
            foreach (var locator in Addressables.ResourceLocators)
            {
                foreach (var key in locator.Keys)
                    keys.Add(key);
            }

            var asyncHandle = Addressables.GetDownloadSizeAsync(keys);
            await asyncHandle;

            long downloadBytes = asyncHandle.Result;
            Addressables.Release(asyncHandle);

            return downloadBytes;
        }

        public static void Release<T>(T asset)
        {
            Addressables.Release(asset);
        }

        /// <summary>실패하면 핸들을 해제하고 default 를 돌려준다.</summary>
        public static T LoadAsset<T>(string key)
        {
            AsyncOperationHandle<T> handle = default;
            System.Exception error = null;
            try
            {
                handle = Addressables.LoadAssetAsync<T>(key);
                handle.WaitForCompletion();
            }
            catch (System.Exception e)
            {
                error = e;
            }

            if (IsSucceeded(handle, error))
                return handle.Result;

            ReleaseFailed(handle, key, $"LoadAsset<{typeof(T).Name}>", error);
            return default;
        }

        /// <summary>실패하면 핸들을 해제하고 default 를 돌려준다.</summary>
        public static async UniTask<T> LoadAssetAsync<T>(string key)
        {
            AsyncOperationHandle<T> handle = default;
            System.Exception error = null;
            try
            {
                handle = Addressables.LoadAssetAsync<T>(key);
                await handle;
            }
            catch (System.Exception e)
            {
                error = e;
            }

            if (IsSucceeded(handle, error))
                return handle.Result;

            ReleaseFailed(handle, key, $"LoadAssetAsync<{typeof(T).Name}>", error);
            return default;
        }

        /// <summary>실패하면 핸들을 해제하고 null 을 돌려준다.</summary>
        public static IList<T> LoadAssets<T>(string key)
        {
            AsyncOperationHandle<IList<T>> handle = default;
            System.Exception error = null;
            try
            {
                handle = Addressables.LoadAssetsAsync<T>(key);
                handle.WaitForCompletion();
            }
            catch (System.Exception e)
            {
                error = e;
            }

            if (IsSucceeded(handle, error))
                return handle.Result;

            ReleaseFailed(handle, key, $"LoadAssets<{typeof(T).Name}>", error);
            return null;
        }

        /// <summary>실패하면 핸들을 해제하고 null 을 돌려준다.</summary>
        public static async UniTask<IList<T>> LoadAssetsAsync<T>(string key)
        {
            AsyncOperationHandle<IList<T>> handle = default;
            System.Exception error = null;
            try
            {
                handle = Addressables.LoadAssetsAsync<T>(key);
                await handle;
            }
            catch (System.Exception e)
            {
                error = e;
            }

            if (IsSucceeded(handle, error))
                return handle.Result;

            ReleaseFailed(handle, key, $"LoadAssetsAsync<{typeof(T).Name}>", error);
            return null;
        }

        /// <summary>실패하면 핸들을 해제하고 default 를 돌려준다.</summary>
        public static async UniTask<T> InstantiateAsync<T>(string key, Transform parent = null)
        {
            GameObject go = await InstantiateAsync(key, parent);
            return go != null ? go.GetComponent<T>() : default;
        }

        /// <summary>실패하면 핸들을 해제하고 null 을 돌려준다.</summary>
        public static async UniTask<GameObject> InstantiateAsync(string key, Transform parent = null)
        {
            AsyncOperationHandle<GameObject> handle = default;
            System.Exception error = null;
            try
            {
                handle = Addressables.InstantiateAsync(key, parent);
                await handle;
            }
            catch (System.Exception e)
            {
                error = e;
            }

            return AttachInstance(handle, key, "InstantiateAsync", error);
        }

        /// <summary>실패하면 핸들을 해제하고 default 를 돌려준다.</summary>
        public static T Instantiate<T>(string key, Transform parent = null)
        {
            GameObject go = Instantiate(key, parent);
            return go != null ? go.GetComponent<T>() : default;
        }

        /// <summary>실패하면 핸들을 해제하고 null 을 돌려준다.</summary>
        public static GameObject Instantiate(string key, Transform parent = null)
        {
            AsyncOperationHandle<GameObject> handle = default;
            System.Exception error = null;
            try
            {
                handle = Addressables.InstantiateAsync(key, parent);
                handle.WaitForCompletion();
            }
            catch (System.Exception e)
            {
                error = e;
            }

            return AttachInstance(handle, key, "Instantiate", error);
        }

        private static GameObject AttachInstance(AsyncOperationHandle<GameObject> handle, string key, string op, System.Exception error)
        {
            if (IsSucceeded(handle, error) && handle.Result != null)
            {
                GameObject go = handle.Result;
                go.AddComponent<AssetInstanceHandler>().Initialize(handle);
                return go;
            }

            ReleaseFailed(handle, key, op, error);
            return null;
        }

        private static bool IsSucceeded(AsyncOperationHandle handle, System.Exception error)
        {
            return error == null && handle.IsValid() && handle.Status == AsyncOperationStatus.Succeeded;
        }

        private static void ReleaseFailed(AsyncOperationHandle handle, string key, string op, System.Exception error)
        {
            string reason = error?.Message ?? (handle.IsValid() ? handle.OperationException?.Message : null);
            Debug.LogWarning($"[AssetManager] {op} failed: {key}{(string.IsNullOrEmpty(reason) ? string.Empty : $" ({reason})")}");

            if (handle.IsValid())
                Addressables.Release(handle);
        }
    }
}