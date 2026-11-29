using HexEditor.Core.Model;
using HexEditor.Model;
using System;

namespace HexEditor.Core.Selection;

public interface ISelection
{
	SelectionSpan? Span { get; }

	bool IsEmpty => Span is null or { Span.IsEmpty: true };

	event EventHandler<SelectionChangedEventArgs>? SelectionChanged;

#pragma warning disable CA1716 // the library is for C#, where Select is no keyword
	void Select(SnapshotPoint anchorPoint, SnapshotPoint activePoint);
	void Select(SnapshotSpan span, bool isReversed = false);
#pragma warning restore CA1716

	void MoveActivePointToPreviousByte();
	void MoveActivePointToNextByte();

	void MoveActivePointUpByRow();
	void MoveActivePointDownByRow();

	void MoveActivePointToHome();
	void MoveActivePointToEnd();

	void MoveActivePointToRowStart();
	void MoveActivePointToRowEnd();

	void MoveActivePointToPreviousColumnGroup();
	void MoveActivePointToNextColumnGroup();

	void SelectTo(SnapshotPoint activePoint);

	void SelectAll();

	void Replace(ReadOnlySpan<byte> data);

	void Clear();
}