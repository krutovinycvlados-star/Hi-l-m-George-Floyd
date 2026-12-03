using System.Runtime.CompilerServices;

namespace PhysicsSandbox;

// xorshift32: быстрее Math.random() и детерминированный
public struct Rng
{
    uint s;
    public Rng(uint seed) { s = seed == 0 ? 2463534242u : seed; }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public uint Next() { s ^= s << 13; s ^= s >> 17; s ^= s << 5; return s; }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public float F() => (Next() >> 8) * (1f / 16777216f);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Int(int n) => (int)((ulong)Next() * (ulong)n >> 32);

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public int Sign() => (Next() & 1) == 0 ? -1 : 1;
}
