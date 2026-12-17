using System;

namespace Game.Presentation.World.Streaming
{
    public readonly struct StreamingChunkCoord : IEquatable<StreamingChunkCoord>
    {
        public readonly int X;
        public readonly int Y;

        public StreamingChunkCoord(int x, int y)
        {
            X = x;
            Y = y;
        }

        public bool Equals(StreamingChunkCoord other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is StreamingChunkCoord other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(X, Y);
        public override string ToString() => $"Chunk({X}, {Y})";

        public int ChebyshevDistanceTo(StreamingChunkCoord other)
        {
            return Math.Max(Math.Abs(X - other.X), Math.Abs(Y - other.Y));
        }
    }
}
