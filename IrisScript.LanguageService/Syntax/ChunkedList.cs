using System.Collections;

namespace IrisScript.LanguageService.Syntax;

/// <summary>
/// A list that grows by chunks too small for the large object heap, which a large document's tokens fill.
/// </summary>
/// <remarks>
/// An editor parses a document on every key, and a list that doubles one array would put each large document's tokens
/// on the large object heap, whose collections pause the editor.
/// </remarks>
internal sealed class ChunkedList<T> : IReadOnlyList<T>
{
	private const int ChunkShift = 11;
	private const int ChunkSize = 1 << ChunkShift;

	private readonly List<T[]> _chunks = [];

	public int Count { get; private set; }

	public T this[int index]
	{
		get
		{
			ArgumentOutOfRangeException.ThrowIfNegative(index);
			ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(index, Count);

			return _chunks[index >> ChunkShift][index & (ChunkSize - 1)];
		}
	}

	internal void Add(T item)
	{
		if ((Count & (ChunkSize - 1)) == 0)
			_chunks.Add(new T[ChunkSize]);

		_chunks[^1][Count & (ChunkSize - 1)] = item;
		Count++;
	}

	internal void AddRange(List<T> items)
	{
		foreach (T item in items)
			Add(item);
	}

	public IEnumerator<T> GetEnumerator()
	{
		for (int index = 0; index < Count; index++)
			yield return _chunks[index >> ChunkShift][index & (ChunkSize - 1)];
	}

	IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
