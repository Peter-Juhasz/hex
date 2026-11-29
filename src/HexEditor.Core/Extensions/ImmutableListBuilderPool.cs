using Microsoft.Extensions.ObjectPool;
using System.Collections.Immutable;

namespace HexEditor;

// the pool is per item type, so it is the generic type that holds it, and the members that use it
#pragma warning disable CA1000 // Do not declare static members on generic types
public static partial class ImmutableListBuilderPool<T>
{
	public static readonly ObjectPool<ImmutableList<T>.Builder> Default = DefaultPool.Create(Policy.Instance);

	public static ObjectPool<ImmutableList<T>.Builder> Create(int size = 20)
		=> DefaultPool.Create(Policy.Instance, size);

	public static PooledObject<ImmutableList<T>.Builder> GetPooledObject()
		=> Default.GetPooledObject();

	public static PooledObject<ImmutableList<T>.Builder> GetPooledObject(out ImmutableList<T>.Builder list)
		=> Default.GetPooledObject(out list);

	private sealed class Policy : IPooledObjectPolicy<ImmutableList<T>.Builder>
	{
		public static readonly Policy Instance = new();

		public ImmutableList<T>.Builder Create() => ImmutableList.CreateBuilder<T>();
		public bool Return(ImmutableList<T>.Builder list)
		{
			list.Clear();
			return true;
		}
	}
}
#pragma warning restore CA1000

