using Microsoft.Win32.SafeHandles;

namespace HexEditor.Core.Model;

public sealed class SafeFileHandleBinaryDataSource(SafeFileHandle handle) : IBinaryDataSource
{
	public long Length { get; } = RandomAccess.GetLength(handle);

	public async ValueTask CopyToAsync(long offset, Memory<byte> destination, CancellationToken cancellationToken)
	{
		ArgumentOutOfRangeException.ThrowIfNegative(offset);

		var read = await RandomAccess.ReadAsync(handle, destination, offset, cancellationToken).ConfigureAwait(false);
		if (read < destination.Length)
		{
			throw new ArgumentOutOfRangeException(nameof(destination));
		}
	}

	public ValueTask DisposeAsync()
	{
		handle.Dispose();
		return ValueTask.CompletedTask;
	}
}
