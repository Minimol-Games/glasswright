using System;

namespace Glasswright.Framework.Content
{
    /// <summary>Uma família de vidro e um valor (m² ou xelins), na ordem do HTML.</summary>
    [Serializable]
    public struct FamilyAmountData
    {
        public string Family;
        public double Value;

        public FamilyAmountData(string family, double value)
        {
            Family = family;
            Value = value;
        }
    }
}
