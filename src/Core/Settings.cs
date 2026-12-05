using System;
using System.Collections.Generic;
using Microsoft.Win32;

namespace Savers
{
    /// <summary>One setting: a slider when it has no choices, a drop-down list when it has.</summary>
    internal sealed class Option
    {
        public string Key, Caption;
        public int Min, Max, Default, Tick = 1;
        public string[] Choices;

        public static Option Slider(string key, string caption, int min, int max, int fallback, int tick)
        {
            Option o = new Option();
            o.Key = key;
            o.Caption = caption;
            o.Min = min;
            o.Max = max;
            o.Default = fallback;
            o.Tick = tick;
            return o;
        }

        public static Option Choice(string key, string caption, int fallback, params string[] choices)
        {
            Option o = new Option();
            o.Key = key;
            o.Caption = caption;
            o.Min = 0;
            o.Max = choices.Length - 1;
            o.Default = fallback;
            o.Choices = choices;
            return o;
        }
    }

    /// <summary>The product's options, stored per user under its registry key.</summary>
    internal sealed class Settings
    {
        readonly Dictionary<string, int> values = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        public Settings()
        {
            foreach (Option option in Product.Options) values[option.Key] = option.Default;
        }

        public int this[string key]
        {
            get { return values[key]; }
            set
            {
                Option option = Find(key);
                values[option.Key] = Math.Max(option.Min, Math.Min(option.Max, value));
            }
        }

        public static Settings Load()
        {
            Settings settings = new Settings();
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(Product.KeyPath))
                {
                    if (key == null) return settings;
                    foreach (Option option in Product.Options)
                    {
                        object value = key.GetValue(option.Key);
                        if (value is int) settings[option.Key] = (int)value;
                    }
                }
            }
            catch (Exception) { }
            return settings;
        }

        public void Save()
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(Product.KeyPath))
            {
                foreach (Option option in Product.Options)
                    key.SetValue(option.Key, values[option.Key], RegistryValueKind.DWord);
            }
        }

        /// <summary>Applies a "Key=value" override, as the developer switches accept.</summary>
        public void Assign(string assignment)
        {
            int equals = assignment.IndexOf('=');
            if (equals <= 0) throw new ArgumentException("Expected Key=value, got " + assignment);
            this[assignment.Substring(0, equals).Trim()] = int.Parse(assignment.Substring(equals + 1).Trim());
        }

        static Option Find(string key)
        {
            foreach (Option option in Product.Options)
                if (string.Equals(option.Key, key, StringComparison.OrdinalIgnoreCase)) return option;
            throw new ArgumentException("No setting called " + key);
        }
    }
}
