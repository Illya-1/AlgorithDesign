using System.Runtime.CompilerServices;

namespace MetaheuristicAlgorithms.ACO;

public sealed class SymmetricMatrix<T> where T : unmanaged
{
    private readonly T[] _data;

    public int Size { get; }

    public SymmetricMatrix(int size)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(size);
        Size = size;
        _data = new T[size * size];
    }

    public T this[int row, int col]
    {
        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        get => _data[row * Size + col];

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        set
        {
            int size = Size;
            _data[row * size + col] = value;
            _data[col * size + row] = value;
        }
    }

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<T> AsSpan() => _data;

    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public ReadOnlySpan<T> AsReadOnlySpan() => _data;
}