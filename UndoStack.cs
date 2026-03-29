using System;
using System.Collections.Generic;

namespace KonsolMetin
{
    public class EditorState
    {
        public List<string> Lines { get; set; }
        public int CursorX { get; set; }
        public int CursorY { get; set; }

        public EditorState(List<string> lines, int cursorX, int cursorY)
        {
            Lines = new List<string>(lines);
            CursorX = cursorX;
            CursorY = cursorY;
        }
    }

    public class UndoStack
    {
        private Stack<EditorState> _history;
        private EditorCore _editor;

        public UndoStack(EditorCore editor)
        {
            _history = new Stack<EditorState>();
            _editor = editor;
        }

        public void Snapshot()
        {
            _history.Push(new EditorState(new List<string>(_editor.Lines), _editor.CursorX, _editor.CursorY));
            if (_history.Count > 100)
            {
                var temp = new List<EditorState>(_history);
                temp.RemoveAt(temp.Count - 1);
                temp.Reverse();
                _history = new Stack<EditorState>(temp);
            }
        }

        public void Undo()
        {
            if (_history.Count > 0)
            {
                var state = _history.Pop();
                _editor.Lines.Clear();
                _editor.Lines.AddRange(state.Lines);
                _editor.CursorX = state.CursorX;
                _editor.CursorY = state.CursorY;
                _editor.ClearSelection();
                _editor.IsDirty = true;
            }
        }
    }
}
