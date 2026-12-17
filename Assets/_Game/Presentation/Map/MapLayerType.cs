using System;

namespace Game.Presentation.Map
{
    /// <summary>
    /// Supported civilization map layers. Each layer can be independently toggled.
    /// </summary>
    [Flags]
    public enum MapLayerType : uint
    {
        None            = 0,
        Geography       = 1 << 0,
        Political       = 1 << 1,
        Population      = 1 << 2,
        Economy         = 1 << 3,
        Resources       = 1 << 4,
        Trade           = 1 << 5,
        Military        = 1 << 6,
        Diplomacy       = 1 << 7,
        Infrastructure  = 1 << 8,
        Health          = 1 << 9,
        Culture         = 1 << 10,
        Science         = 1 << 11,
        Projects        = 1 << 12,
        History         = 1 << 13,
        Agriculture     = 1 << 14,
        Environment     = 1 << 15,
        All             = 0xFFFF
    }
}
