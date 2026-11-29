using HexEditor.Core.Model;

namespace HexEditor.Model;

public interface IBinarySnapshot
{
	IBinaryDataSource Source { get; }

	ValueTask CopyToAsync(long offset, Memory<byte> destination, CancellationToken cancellationToken);

    long Length { get; }

	IBinarySnapshot? Previous { get; }

	IBinarySnapshot Apply(BinaryEdit edit) => throw new NotImplementedException();
}

public static partial class Extensions
{
	extension(IBinarySnapshot snapshot)
	{
		public SnapshotPoint Start => new(snapshot, 0);

		public SnapshotPoint End => new(snapshot, snapshot.Length);

		public SnapshotSpan Span => new(snapshot, new(0, snapshot.Length));

		public SnapshotSpan Slice(long offset, long length)
		{
			ArgumentOutOfRangeException.ThrowIfNegative(offset);
			ArgumentOutOfRangeException.ThrowIfGreaterThan(offset, snapshot.Length);
			ArgumentOutOfRangeException.ThrowIfNegative(length);
			ArgumentOutOfRangeException.ThrowIfGreaterThan(length, snapshot.Length - offset);

			return new SnapshotSpan(snapshot, new LongSpan(offset, length));
		}

		public SnapshotSpan Slice(long offset) => snapshot.Slice(offset, snapshot.Length - offset);
	}
}