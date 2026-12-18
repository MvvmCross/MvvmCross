// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MS-PL license.
// See the LICENSE file in the project root for more information.
#nullable enable
using MvvmCross.ViewModels;

namespace MvvmCross.Platforms.Android.Views
{
    public class MvxSingleViewModelCache
        : IMvxSingleViewModelCache
    {
        private const string BundleCacheKey = "__mvxVMCacheKey";
        private const string BundleProcessKey = "__mvxVMCacheProcessKey";

        // The counter restarts in every process, so a bundle saved by an earlier process could match it and get
        // another view's view model after process death. Bundles therefore also carry a key unique to this process.
        private readonly string _processKey = Guid.NewGuid().ToString("N");

        private int _counter;

        private WeakReference<IMvxViewModel>? _currentViewModel;

        public void Cache(IMvxViewModel toCache, Bundle bundle)
        {
            _currentViewModel = new WeakReference<IMvxViewModel>(toCache);
            _counter++;

            bundle.PutInt(BundleCacheKey, _counter);
            bundle.PutString(BundleProcessKey, _processKey);
        }

        public IMvxViewModel? GetAndClear(Bundle? bundle)
        {
            try
            {
                if (bundle == null)
                    return null;

                if (_currentViewModel?.TryGetTarget(out var storedViewModel) == true)
                {
                    var key = bundle.GetInt(BundleCacheKey);
                    var processKey = bundle.GetString(BundleProcessKey);
                    var toReturn = key == _counter && processKey == _processKey ? storedViewModel : null;
                    return toReturn;
                }
            }
            finally
            {
                _currentViewModel = null;
            }

            return null;
        }
    }
}
