namespace LongCentury.Sim;

public sealed class Rng(uint seed)
{
    private uint _state = seed;

    public uint NextUInt32()
    {
        _state ^= _state << 13;
        _state ^= _state >> 17;
        _state ^= _state << 5;
        return _state;
    }

    public double NextDouble() => NextUInt32() / 4294967296.0;
}
