using System;
using UnityEngine;

namespace Armalv.Localization
{
    [Serializable]
    public struct Locale : IEquatable<Locale>
    {
        [Tooltip("BCP-47-style code, e.g. \"en\", \"lv\", \"pt-BR\". This is what you pass to SetLocale().")]
        [SerializeField] private string code;

        [Tooltip("Optional human-readable name shown in language pickers. Falls back to the code.")]
        [SerializeField] private string displayName;

        public Locale(string code, string displayName = null)
        {
            this.code = code;
            this.displayName = displayName;
        }

        public string Code => string.IsNullOrEmpty(code) ? string.Empty : code.Trim();

        public string DisplayName => string.IsNullOrEmpty(displayName) ? Code : displayName.Trim();

        public bool IsValid => !string.IsNullOrEmpty(Code);

        public bool Equals(Locale other) => CodesEqual(Code, other.Code);
        public override bool Equals(object obj) => obj is Locale other && Equals(other);
        public override int GetHashCode() => Code.ToLowerInvariant().GetHashCode();
        public override string ToString() => Code;

        public static bool CodesEqual(string a, string b) =>
            string.Equals(a?.Trim(), b?.Trim(), StringComparison.OrdinalIgnoreCase);
    }
}
