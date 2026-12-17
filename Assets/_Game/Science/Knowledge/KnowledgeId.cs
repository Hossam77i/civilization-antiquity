using System;

namespace Game.Science.Knowledge
{
    /// <summary>
    /// Deterministic, compact value identity for a canonical scientific or technical knowledge record.
    /// Independent of runtime addresses, Unity InstanceIDs, or hash codes.
    /// </summary>
    public readonly struct KnowledgeId : IEquatable<KnowledgeId>, IComparable<KnowledgeId>
    {
        public readonly uint Value;

        public KnowledgeId(uint value)
        {
            Value = value;
        }

        public static KnowledgeId None => new(0);

        public bool IsValid => Value > 0;

        public bool Equals(KnowledgeId other) => Value == other.Value;

        public override bool Equals(object obj) => obj is KnowledgeId other && Equals(other);

        public override int GetHashCode() => (int)Value;

        public int CompareTo(KnowledgeId other) => Value.CompareTo(other.Value);

        public override string ToString() => $"K#{Value}";

        public static bool operator ==(KnowledgeId left, KnowledgeId right) => left.Value == right.Value;

        public static bool operator !=(KnowledgeId left, KnowledgeId right) => left.Value != right.Value;

        public static bool operator <(KnowledgeId left, KnowledgeId right) => left.Value < right.Value;

        public static bool operator <=(KnowledgeId left, KnowledgeId right) => left.Value <= right.Value;

        public static bool operator >(KnowledgeId left, KnowledgeId right) => left.Value > right.Value;

        public static bool operator >=(KnowledgeId left, KnowledgeId right) => left.Value >= right.Value;

        public static implicit operator uint(KnowledgeId id) => id.Value;

        public static explicit operator KnowledgeId(uint value) => new(value);
    }
}
