using System;

namespace Game.Core.Random
{
    /// <summary>
    /// Explicit, 128-bit internal state snapshot of a deterministic random stream,
    /// paired with a monotonic consumption counter for synchronization diagnostics.
    /// </summary>
    [Serializable]
    public struct DeterministicRandomState : IEquatable<DeterministicRandomState>
    {
        public ulong State0;
        public ulong State1;
        public ulong InvocationCount;

        public DeterministicRandomState(ulong state0, ulong state1, ulong invocationCount = 0)
        {
            State0 = state0;
            State1 = state1;
            InvocationCount = invocationCount;
        }

        public bool Equals(DeterministicRandomState other)
        {
            return State0 == other.State0 &&
                   State1 == other.State1 &&
                   InvocationCount == other.InvocationCount;
        }

        public override bool Equals(object obj) => obj is DeterministicRandomState other && Equals(other);

        public override int GetHashCode()
        {
            return HashCode.Combine(State0, State1, InvocationCount);
        }

        public static bool operator ==(DeterministicRandomState left, DeterministicRandomState right) => left.Equals(right);
        public static bool operator !=(DeterministicRandomState left, DeterministicRandomState right) => !left.Equals(right);

        public override string ToString() => $"[s0: {State0:X16}, s1: {State1:X16}, invocations: {InvocationCount}]";
    }
}
