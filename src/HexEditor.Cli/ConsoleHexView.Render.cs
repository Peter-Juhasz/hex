using HexEditor.Core.ViewModel;
using System.Collections.Immutable;

namespace HexEditor.ViewModel;

internal partial class ConsoleHexView
{
	private const string UppercaseHexDigits = "0123456789ABCDEF";
	private const string LowercaseHexDigits = "0123456789abcdef";

	private int CalculateBytesPerRow(int windowWidth)
	{
		var theme = _theme;

		var usableWidth = windowWidth - (
			// Address
			(theme?.AddressMargin?.Visible == false ? 0 : (
				(theme?.AddressMargin?.Margin?.Left ?? 0) +
				(theme?.AddressMargin?.Border?.Left != null ? 1 : 0) +
				(theme?.AddressMargin?.Padding?.Left ?? 0) +
				Math.Max(MinimumAddressLength, theme?.AddressMargin?.MinimumWidth ?? 0) +
				(theme?.AddressMargin?.ShowSuffix == true ? 1 : 0) +
				(theme?.AddressMargin?.Padding?.Right ?? 0) +
				(theme?.AddressMargin?.Border?.Right != null ? 1 : 0) +
				(theme?.AddressMargin?.Margin?.Right ?? 0)
			)) +

			// Hex
			(theme?.HexView?.Visible == false ? 0 : (
				(theme?.HexView?.Margin?.Left ?? 0) +
				(theme?.HexView?.Border?.Left != null ? 1 : 0) +
				(theme?.HexView?.Padding?.Left ?? 0) +
				(theme?.HexView?.Padding?.Right ?? 0) +
				(theme?.HexView?.Border?.Right != null ? 1 : 0) +
				(theme?.HexView?.Margin?.Right ?? 0)
			)) +

			// ASCII
			(theme?.AsciiView?.Visible == false ? 0 : (
				(theme?.AsciiView?.Margin?.Left ?? 0) +
				(theme?.AsciiView?.Border?.Left != null ? 1 : 0) +
				(theme?.AsciiView?.Padding?.Left ?? 0) +
				(theme?.AsciiView?.Padding?.Right ?? 0) +
				(theme?.AsciiView?.Border?.Right != null ? 1 : 0) +
				(theme?.AsciiView?.Margin?.Right ?? 0)
			)) +

			// scrollbar
			(theme?.Scrollbar == null ? 0 : (
				(theme?.Scrollbar?.Margin?.Left ?? 0) +
				1 + // Scrollbar width
				(theme?.Scrollbar?.Margin?.Right ?? 0)
			)) +

			// Padding
			(theme?.Padding?.Left ?? 0) +
			(theme?.Padding?.Right ?? 0)
		);
		return (int)MathF.Floor(usableWidth / (
			1 + // Space
			(theme?.HexView?.Visible == false ? 0 : (
				2 + // Hex byte
				(theme?.HexView?.ColumnGroupingSize is int grouping ? 1f / grouping : 0) // Extra spaces for grouping
			)) +
			(theme?.AsciiView?.Visible == false ? 0 : (
				1 + // ASCII representation
				(theme?.AsciiView?.ColumnGroupingSize is int grouping2 ? 1f / grouping2 : 0) // Extra spaces for grouping
			))
		));
	}

	private long CalculateTotalRows(int bytesPerRow)
	{
		var totalRows = _viewBuffer.Length / bytesPerRow;

		if (_theme?.RowGroupingSize is int groupingSize && groupingSize > 0)
		{
			var extraRows = (totalRows - 1) / groupingSize;
			totalRows += extraRows;
		}

		return totalRows;
	}

	public async Task InvalidateAsync(CancellationToken cancellationToken)
	{
		_visibleRows = await CreateVisibleRowsAsync(cancellationToken);
		Render();
	}

	private async Task<ImmutableArray<IConsoleHexViewRow>> CreateVisibleRowsAsync(CancellationToken cancellationToken)
	{
		if (Columns == -1)
		{
			throw new InvalidOperationException("View has not been initialized. Call ResizeAsync first.");
		}

		if (_viewBuffer.Length == 0)
		{
			return [];
		}

		var rows = new List<IConsoleHexViewRow>(RowsPerScreen);

		// render rows
		for (int screenRowIndex = 0; screenRowIndex < RowsPerScreen; screenRowIndex++)
		{
			var virtualRowIndex = FirstVisibleRowIndex + screenRowIndex;
			if (virtualRowIndex <= LastVisibleRowIndex)
			{
				var row = await TryGetRow(virtualRowIndex, cancellationToken);
				if (row != null)
				{
					rows.Add(row);
				}
			}
		}

		return rows.ToImmutableArray();
	}

	public void Render()
	{
		var visibleRows = _visibleRows;

		Console.Clear();

		if (visibleRows.IsEmpty)
		{
			return;
		}

		using (UseStyle(_theme?.DefaultStyle))
		{
			// top padding
			if (_theme?.Padding?.Top is int topPadding)
			{
				for (int i = 0; i < topPadding; i++)
				{
					Console.WriteLine();
				}
			}

			// column headers
			if ((_theme?.HexView?.Visible != false && _theme?.HexView?.Header?.Visible == true) ||
				(_theme?.AsciiView?.Visible != false && _theme?.AsciiView?.Header?.Visible == true))
			{
				RenderSpacing(_theme?.Padding?.Left);
				RenderHeader();
				RenderSpacing(_theme?.Padding?.Right);
				Console.WriteLine();
			}

			// render rows
			var firstVisibleRowIndex = FirstVisibleRowIndex;
			var screenRowIndex = 0;
			foreach (var row in visibleRows)
			{
				// empty row for grouping
				while (row.Index - firstVisibleRowIndex > screenRowIndex)
				{
					RenderSpacing(_theme?.Padding?.Left);
					RenderEmptyRow();
					RenderScrollBar(screenRowIndex);
					RenderSpacing(_theme?.Padding?.Right);
					if (screenRowIndex < Rows - 1)
					{
						Console.WriteLine();
					}
					screenRowIndex++;
				}

				// render row
				RenderSpacing(_theme?.Padding?.Left);
				RenderRow(row);
				RenderScrollBar(screenRowIndex);
				RenderSpacing(_theme?.Padding?.Right);

				if (screenRowIndex < Rows - 1)
				{
					Console.WriteLine();
				}

				screenRowIndex++;
			}

			// bottom padding
			if (_theme?.Padding?.Bottom is int bottomPadding)
			{
				for (int i = 0; i < bottomPadding; i++)
				{
					Console.WriteLine();
				}
			}
		}

		Console.ResetColor();
	}

	private void RenderScrollBar(int screenRowIndex)
	{
		if (_theme?.Scrollbar != null)
		{
			RenderSpacing(_theme.Scrollbar.Margin?.Left);

			if (screenRowIndex >= VerticalScrollbarThumbScreenRowStartIndex && screenRowIndex <= VerticalScrollbarThumbScreenRowStartIndex + VerticalScrollbarThumbScreenRowHeight)
			{
				using (UseStyle(_theme.Scrollbar.ThumbStyle))
				{
					Console.Write('█');
				}
			}
			else
			{
				using (UseStyle(_theme.Scrollbar.TrackStyle))
				{
					Console.Write('|');
				}
			}

			RenderSpacing(_theme.Scrollbar.Margin?.Right);
		}
	}

	private void RenderHeader()
	{
		var addressStyle = _theme?.AddressMargin;
		if (addressStyle?.Visible != false)
		{
			RenderSpacing(addressStyle?.Margin?.Left);
			RenderVerticalBorder(addressStyle?.Border?.Left);
			RenderSpacing(addressStyle?.Padding?.Left);
			using (UseStyle(addressStyle?.TextStyle))
			{
				var addressLength = Math.Max(MinimumAddressLength, addressStyle?.MinimumWidth ?? 0);
				RenderSpacing(addressLength);
			}
			RenderSpacing(addressStyle?.Margin?.Right);
			RenderVerticalBorder(addressStyle?.Border?.Right);
			RenderSpacing(addressStyle?.Padding?.Right);
		}

		var hexViewStyle = _theme?.HexView;
		if (hexViewStyle?.Visible != false)
		{
			RenderSpacing(hexViewStyle?.Margin?.Left);
			RenderVerticalBorder(hexViewStyle?.Border?.Left);
			RenderSpacing(hexViewStyle?.Padding?.Left);
			using (UseStyle(_theme?.HexView?.TextStyle))
			{
				if (_theme?.HexView?.Header?.Visible == true)
				{
					using (UseStyle(_theme?.HexView?.Header?.Style))
					{
						var format = (_theme?.HexView?.Header?.LetterCasing ?? _theme?.HexView?.LetterCasing) == LetterCasing.Lower ? "x2" : "X2";

						Span<char> formatBuffer = stackalloc char[2];
						for (int col = 0; col < Columns; col++)
						{
							col.TryFormat(formatBuffer, out _, format);
							Console.Write(formatBuffer[..2]);
							// separator
							if (col < Columns - 1)
							{
								Console.Write(' ');
								if (_theme?.HexView?.ColumnGroupingSize is int groupingSize)
								{
									if ((col + 1) % groupingSize == 0)
									{
										Console.Write(' ');
									}
								}
							}
						}
					}
				}
				else
				{
					RenderSpacing(CalculateHexRenderLength(Columns));
				}
			}
			RenderSpacing(hexViewStyle?.Padding?.Right);
			RenderVerticalBorder(hexViewStyle?.Border?.Right);
			RenderSpacing(hexViewStyle?.Margin?.Right);
		}

		var asciiViewStyle = _theme?.AsciiView;
		if (asciiViewStyle?.Visible != false)
		{
			RenderSpacing(asciiViewStyle?.Margin?.Left);
			RenderVerticalBorder(asciiViewStyle?.Border?.Left);
			RenderSpacing(asciiViewStyle?.Padding?.Left);
			using (UseStyle(asciiViewStyle?.TextStyle))
			{
				if (_theme?.AsciiView?.Header?.Visible == true)
				{
					using (UseStyle(_theme?.AsciiView?.Header?.Style))
					{
						var digits = _theme?.AsciiView?.Header?.LetterCasing == LetterCasing.Lower ? LowercaseHexDigits : UppercaseHexDigits;

						for (int col = 0; col < Columns; col++)
						{
							Console.Write(digits[col % 16]);

							// separator
							if (col < Columns - 1)
							{
								if (_theme?.AsciiView?.ColumnGroupingSize is int groupingSize)
								{
									if ((col + 1) % groupingSize == 0)
									{
										Console.Write(' ');
									}
								}
							}
						}
					}
				}
				else
				{
					RenderSpacing(Columns);
				}
			}
			RenderSpacing(asciiViewStyle?.Padding?.Right);
			RenderVerticalBorder(asciiViewStyle?.Border?.Right);
			RenderSpacing(asciiViewStyle?.Margin?.Right);
		}
	}

	private static readonly string[] UppercaseHexFormatStrings = ["X0", "X1", "X2", "X3", "X4", "X5", "X6", "X7", "X8", "X9", "X10", "X11", "X12", "X13", "X14", "X15", "X16"];
	private static readonly string[] LowercaseHexFormatStrings = ["x0", "x1", "x2", "x3", "x4", "x5", "x6", "x7", "x8", "x9", "x10", "x11", "x12", "x13", "x14", "x15", "x16"];

	private void RenderRow(IConsoleHexViewRow row)
	{
		var writer = Console.Out;

		Span<char> formatBuffer = stackalloc char[16];

		// Address
		var addressStyle = _theme?.AddressMargin;
		if (addressStyle?.Visible != false)
		{
			RenderSpacing(addressStyle?.Margin?.Left);
			RenderVerticalBorder(addressStyle?.Border?.Left);
			RenderSpacing(addressStyle?.Padding?.Left);
			using (UseStyle(addressStyle?.TextStyle))
			{
				var hexFormatStrings = (addressStyle?.LetterCasing == LetterCasing.Lower) ? LowercaseHexFormatStrings : UppercaseHexFormatStrings;

				var addressLength = Math.Max(MinimumAddressLength, addressStyle?.MinimumWidth ?? 0);
				row.Extent.Span.StartOffset.TryFormat(formatBuffer, out _, hexFormatStrings[addressLength]);
				writer.Write(formatBuffer[..addressLength]);

				if (addressStyle?.ShowSuffix == true)
				{
					writer.Write('h');
				}
			}
			RenderSpacing(addressStyle?.Margin?.Right);
			RenderVerticalBorder(addressStyle?.Border?.Right);
			RenderSpacing(addressStyle?.Padding?.Right);
		}

		var data = row.Data;

		// Hex
		var hexViewStyle = _theme?.HexView;
		if (hexViewStyle?.Visible != false)
		{
			RenderSpacing(hexViewStyle?.Margin?.Left);
			RenderVerticalBorder(hexViewStyle?.Border?.Left);
			RenderSpacing(hexViewStyle?.Padding?.Left);
			using (UseStyle(_theme?.HexView?.TextStyle))
			{
				var format = _theme?.HexView?.LetterCasing == LetterCasing.Lower ? "x2" : "X2";

				int col = 0;
				foreach (var run in row.HexRuns)
				{
					using (UseStyle(run.Style as ConsoleStyle))
					{
						foreach (var value in run.Data.Span)
						{
							// write hex value
							value.TryFormat(formatBuffer, out _, format);
							writer.Write(formatBuffer[..2]);

							// separator
							if (col < data.Length - 1)
							{
								writer.Write(' ');

								if (_theme?.HexView?.ColumnGroupingSize is int groupingSize)
								{
									if ((col + 1) % groupingSize == 0)
									{
										writer.Write(' ');
									}
								}
							}

							col++;
						}
					}
				}

				// fill remaining space
				if (data.Length < Columns)
				{
					var writtenCharacters = CalculateHexRenderLength(data.Length);
					var totalRenderLength = CalculateHexRenderLength(Columns);

					Span<char> emptyBuffer = stackalloc char[totalRenderLength - writtenCharacters];
					emptyBuffer.Fill(' ');
					writer.Write(emptyBuffer);
				}
			}
			RenderSpacing(hexViewStyle?.Padding?.Right);
			RenderVerticalBorder(hexViewStyle?.Border?.Right);
			RenderSpacing(hexViewStyle?.Margin?.Right);
		}

		// ASCII
		var asciiViewStyle = _theme?.AsciiView;
		if (asciiViewStyle?.Visible != false)
		{
			RenderSpacing(asciiViewStyle?.Margin?.Left);
			RenderVerticalBorder(asciiViewStyle?.Border?.Left);
			RenderSpacing(asciiViewStyle?.Padding?.Left);
			using (UseStyle(asciiViewStyle?.TextStyle))
			{
				int col = 0;
				foreach (var run in row.HexRuns)
				{
					using (UseStyle(run.Style as ConsoleStyle))
					{
						foreach (var value in run.Data.Span)
						{
							// write character or dot
							if (value >= 32 && value <= 126)
							{
								writer.Write((char)value);
							}
							else
							{
								writer.Write('.');
							}

							// separator
							if (col < data.Length - 1)
							{
								if (_theme?.AsciiView?.ColumnGroupingSize is int groupingSize)
								{
									if ((col + 1) % groupingSize == 0)
									{
										writer.Write(' ');
									}
								}
							}

							col++;
						}
					}
				}

				// fill remaining space
				if (data.Length < Columns)
				{
					Span<char> emptyBuffer = stackalloc char[Columns - data.Length];
					emptyBuffer.Fill(' ');
					writer.Write(emptyBuffer);
				}
			}
			RenderSpacing(asciiViewStyle?.Padding?.Right);
			RenderVerticalBorder(asciiViewStyle?.Border?.Right);
			RenderSpacing(asciiViewStyle?.Margin?.Right);
		}
	}

	private void RenderEmptyRow()
	{
		var writer = Console.Out;

		// Address
		var addressStyle = _theme?.AddressMargin;
		if (addressStyle?.Visible != false)
		{
			RenderSpacing(addressStyle?.Margin?.Left);
			RenderVerticalBorder(addressStyle?.Border?.Left);
			RenderSpacing(addressStyle?.Padding?.Left);
			using (UseStyle(addressStyle?.TextStyle))
			{
				var addressLength = Math.Max(MinimumAddressLength, addressStyle?.MinimumWidth ?? 0);
				Span<char> emptyAddress = stackalloc char[addressLength];
				emptyAddress.Fill(' ');
				writer.Write(emptyAddress);
			}
			RenderSpacing(addressStyle?.Margin?.Right);
			RenderVerticalBorder(addressStyle?.Border?.Right);
			RenderSpacing(addressStyle?.Padding?.Right);
		}

		// Hex
		var hexViewStyle = _theme?.HexView;
		if (hexViewStyle?.Visible != false)
		{
			RenderSpacing(hexViewStyle?.Margin?.Left);
			RenderVerticalBorder(hexViewStyle?.Border?.Left);
			RenderSpacing(hexViewStyle?.Padding?.Left);
			using (UseStyle(_theme?.HexView?.TextStyle))
			{
				var totalRenderLength = CalculateHexRenderLength(Columns);
				Span<char> emptyBuffer = stackalloc char[totalRenderLength];
				emptyBuffer.Fill(' ');
				writer.Write(emptyBuffer);
			}
			RenderSpacing(hexViewStyle?.Padding?.Right);
			RenderVerticalBorder(hexViewStyle?.Border?.Right);
			RenderSpacing(hexViewStyle?.Margin?.Right);
		}

		// ASCII
		var asciiViewStyle = _theme?.AsciiView;
		if (asciiViewStyle?.Visible != false)
		{
			RenderSpacing(asciiViewStyle?.Margin?.Left);
			RenderVerticalBorder(asciiViewStyle?.Border?.Left);
			RenderSpacing(asciiViewStyle?.Padding?.Left);
			using (UseStyle(asciiViewStyle?.TextStyle))
			{
				Span<char> emptyBuffer = stackalloc char[Columns +
					(_theme?.AsciiView?.ColumnGroupingSize is int groupingSize ? (Columns - 1) / groupingSize : 0)
				];
				emptyBuffer.Fill(' ');
				writer.Write(emptyBuffer);
			}
			RenderSpacing(asciiViewStyle?.Padding?.Right);
			RenderVerticalBorder(asciiViewStyle?.Border?.Right);
			RenderSpacing(asciiViewStyle?.Margin?.Right);
		}
	}

	private int CalculateHexRenderLength(int bytes) =>
		bytes * 2 + // Hex digits
		(bytes - 1) + // Spaces between bytes
		(_theme?.HexView?.ColumnGroupingSize is int groupingSize ? (bytes - 1) / groupingSize : 0) // Extra spaces for grouping
	;

	private static void RenderSpacing(int? length)
	{
		if (length is null or 0)
		{
			return;
		}

		Span<char> buffer = stackalloc char[length.Value];
		buffer.Fill(' ');
		Console.Write(buffer);
	}

	private static void RenderVerticalBorder(BorderStyle? style)
	{
		if (style == null)
		{
			return;
		}

		using (UseStyle(style))
		{
			Console.Write(style.Pattern switch
			{
				BorderPattern.Dot => '.',
				BorderPattern.DotDot => ':',
				BorderPattern.Dashes => '¦',
				BorderPattern.Solid => '|',
				BorderPattern.Double => '║',
				BorderPattern.Full => '█',
				_ => throw new ArgumentOutOfRangeException(nameof(style), style.Pattern, "Unknown border pattern.")
			});
		}
	}

	private static StyleState UseStyle(ConsoleStyle? style)
	{
		var captured = CaptureStyle();

		if (style == null)
		{
			return captured;
		}

		if (style != null)
		{
			if (style.ForegroundColor != null)
			{
				Console.ForegroundColor = style.ForegroundColor.Value;
			}
			if (style.BackgroundColor != null)
			{
				Console.BackgroundColor = style.BackgroundColor.Value;
			}
		}

		return captured;
	}

	private static StyleState CaptureStyle() => new(
		foregroundColor: Console.ForegroundColor,
		backgroundColor: Console.BackgroundColor
	);

	private readonly ref struct StyleState(
		ConsoleColor foregroundColor,
		ConsoleColor backgroundColor
	) : IDisposable
	{
		private readonly ConsoleColor _foregroundColor = foregroundColor;
		private readonly ConsoleColor _backgroundColor = backgroundColor;

		public void Dispose()
		{
			Console.ForegroundColor = _foregroundColor;
			Console.BackgroundColor = _backgroundColor;
		}
	}
}