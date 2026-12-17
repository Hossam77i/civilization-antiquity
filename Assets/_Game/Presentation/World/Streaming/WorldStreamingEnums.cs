using System;

namespace Game.Presentation.World.Streaming
{
    public enum ChunkStreamingState : byte
    {
        Unloaded = 0,
        HeaderLoaded = 1,
        VisualsLoaded = 2,
        ActiveInViewport = 3
    }
}
