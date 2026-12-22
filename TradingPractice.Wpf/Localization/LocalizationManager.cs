using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows;

namespace TradingPractice.Wpf.Localization
{
    public sealed class LocalizationManager : INotifyPropertyChanged
    {
        public const string DefaultCultureName = "en-US";

        private static readonly string[] SupportedCultureNames =
        {
            "en-US",
            "zh-TW",
            "ja-JP"
        };

        private readonly Func<string, IDictionary<string, string>> _resourceLoader;
        private readonly bool _updatesApplicationResources;
        private readonly IDictionary<string, string> _englishResources;
        private IDictionary<string, string> _currentResources;
        private CultureInfo _currentCulture;

        public static LocalizationManager Current { get; } =
            new LocalizationManager(LoadResources, true);

        public static CultureInfo[] SupportedCultures
        {
            get
            {
                return SupportedCultureNames
                    .Select(CultureInfo.GetCultureInfo)
                    .ToArray();
            }
        }

        public event PropertyChangedEventHandler PropertyChanged;

        public CultureInfo CurrentCulture
        {
            get
            {
                return _currentCulture;
            }
        }

        public LocalizationManager()
            : this(LoadResources, true)
        {
        }

        public LocalizationManager(
            Func<string, IDictionary<string, string>> resourceLoader)
            : this(resourceLoader, false)
        {
        }

        private LocalizationManager(
            Func<string, IDictionary<string, string>> resourceLoader,
            bool updatesApplicationResources)
        {
            if (resourceLoader == null)
            {
                throw new ArgumentNullException(nameof(resourceLoader));
            }

            _resourceLoader = resourceLoader;
            _updatesApplicationResources = updatesApplicationResources;
            _englishResources = LoadCultureResources(DefaultCultureName);
            _currentResources = _englishResources;
            _currentCulture = CultureInfo.GetCultureInfo(DefaultCultureName);
            Thread.CurrentThread.CurrentUICulture = _currentCulture;
        }

        public void ChangeCulture(string cultureName)
        {
            string effectiveCultureName = IsSupported(cultureName)
                ? cultureName
                : DefaultCultureName;
            IDictionary<string, string> resources;

            try
            {
                resources = LoadCultureResources(effectiveCultureName);
            }
            catch when (!string.Equals(
                effectiveCultureName,
                DefaultCultureName,
                StringComparison.OrdinalIgnoreCase))
            {
                effectiveCultureName = DefaultCultureName;
                resources = _englishResources;
            }

            _currentResources = resources;
            _currentCulture = CultureInfo.GetCultureInfo(effectiveCultureName);
            Thread.CurrentThread.CurrentUICulture = _currentCulture;

            if (_updatesApplicationResources)
            {
                ApplyApplicationResources(effectiveCultureName);
            }

            PropertyChanged?.Invoke(
                this,
                new PropertyChangedEventArgs(nameof(CurrentCulture)));
        }

        public string GetString(string key)
        {
            string value;

            if (TryGetNonEmptyValue(_currentResources, key, out value))
            {
                return value;
            }

            if (TryGetNonEmptyValue(_englishResources, key, out value))
            {
                return value;
            }

            return key ?? string.Empty;
        }

        public IEnumerable<string> GetResourceKeys(string cultureName)
        {
            string effectiveCultureName = IsSupported(cultureName)
                ? cultureName
                : DefaultCultureName;

            return LoadCultureResources(effectiveCultureName).Keys.ToArray();
        }

        private IDictionary<string, string> LoadCultureResources(string cultureName)
        {
            IDictionary<string, string> resources = _resourceLoader(cultureName);

            if (resources == null)
            {
                throw new InvalidOperationException(
                    $"Localization resources are unavailable for {cultureName}.");
            }

            return resources;
        }

        private static IDictionary<string, string> LoadResources(string cultureName)
        {
            var dictionary = (ResourceDictionary)Application.LoadComponent(
                GetResourceUri(cultureName));
            var resources = new Dictionary<string, string>(StringComparer.Ordinal);

            foreach (object key in dictionary.Keys)
            {
                string stringKey = key as string;
                string value = dictionary[key] as string;

                if (stringKey != null && value != null)
                {
                    resources[stringKey] = value;
                }
            }

            return resources;
        }

        private static bool TryGetNonEmptyValue(
            IDictionary<string, string> resources,
            string key,
            out string value)
        {
            value = null;

            return key != null
                && resources != null
                && resources.TryGetValue(key, out value)
                && !string.IsNullOrWhiteSpace(value);
        }

        private static bool IsSupported(string cultureName)
        {
            return !string.IsNullOrWhiteSpace(cultureName)
                && SupportedCultureNames.Any(name => string.Equals(
                    name,
                    cultureName,
                    StringComparison.OrdinalIgnoreCase));
        }

        private static Uri GetResourceUri(string cultureName)
        {
            return new Uri(
                $"/TradingPractice.Wpf;component/Resources/Strings.{cultureName}.xaml",
                UriKind.Relative);
        }

        private static bool IsLanguageOverrideDictionary(
            ResourceDictionary dictionary)
        {
            if (dictionary?.Source == null)
            {
                return false;
            }

            string source = dictionary.Source.OriginalString;

            return SupportedCultureNames
                .Where(name => !string.Equals(
                    name,
                    DefaultCultureName,
                    StringComparison.OrdinalIgnoreCase))
                .Any(name => source.EndsWith(
                    $"/Resources/Strings.{name}.xaml",
                    StringComparison.OrdinalIgnoreCase));
        }

        private static void ApplyApplicationResources(string cultureName)
        {
            Application application = Application.Current;

            if (application == null)
            {
                return;
            }

            IList<ResourceDictionary> dictionaries =
                application.Resources.MergedDictionaries;
            int insertionIndex = dictionaries.Count;

            for (int index = dictionaries.Count - 1; index >= 0; index--)
            {
                if (!IsLanguageOverrideDictionary(dictionaries[index]))
                {
                    continue;
                }

                insertionIndex = index;
                dictionaries.RemoveAt(index);
            }

            if (insertionIndex > dictionaries.Count)
            {
                insertionIndex = dictionaries.Count;
            }

            if (!string.Equals(
                cultureName,
                DefaultCultureName,
                StringComparison.OrdinalIgnoreCase))
            {
                dictionaries.Insert(
                    insertionIndex,
                    new ResourceDictionary
                    {
                        Source = GetResourceUri(cultureName)
                    });
            }
        }
    }
}
