using Microsoft.Extensions.ObjectPool;
using System.Collections.Immutable;

namespace HexEditor;

// the pool is per item type, so it is the generic type that holds it, and the members that use it
#pragma warning disable CA1000 // Do not declare static members on generic types
public static partial class ImmutableArrayBuilderPool<T>
{
	public static readonly ObjectPool<ImmutableArray<T>.Builder> Default = DefaultPool.Create(Policy.Instance);

	public static ObjectPool<ImmutableArray<T>.Builder> Create(int size = 20)
		=> DefaultPool.Create(Policy.Instance, size);

	public static PooledObject<ImmutableArray<T>.Builder> GetPooledObject()
		=> Default.GetPooledObject();

	public static PooledObject<ImmutableArray<T>.Builder> GetPooledObject(out ImmutableArray<T>.Builder list)
		=> Default.GetPooledObject(out list);

	private sealed class Policy : IPooledObjectPolicy<ImmutableArray<T>.Builder>
	{
		public static readonly Policy Instance = new();

		public ImmutableArray<T>.Builder Create() => ImmutableArray.CreateBuilder<T>();

		public bool Return(ImmutableArray<T>.Builder list)
		{
			list.Clear();

			if (list.Capacity > DefaultPool.MaximumItemCount)
			{
				list.Capacity = DefaultPool.MaximumItemCount;
			}

			return true;
		}
	}
}
#pragma warning restore CA1000
