using System;
using Glasswright.Core.Content;

namespace Glasswright.Framework.Content
{
    /// <summary>Uma batida da agenda (HTML: AGENDA).</summary>
    [Serializable]
    public struct AgendaBeatData
    {
        public BeatType Type;
        public string OrderId;
        public int Skip;
    }
}
