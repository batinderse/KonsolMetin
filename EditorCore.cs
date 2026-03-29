using System;
using System.Collections.Generic;

namespace KonsolMetin
{
    public class EditorCore
    {
        public List<string> Lines { get; set; }
        public int CursorX { get; set; }
        public int CursorY { get; set; }

        public Action? SaveState { get; set; }

        public int ScrollX { get; set; }
        public int ScrollY { get; set; }

        public bool IsDirty { get; set; } = false;

        public int SelectionStartX { get; set; } = -1;
        public int SelectionStartY { get; set; } = -1;

        public static string ClipboardData { get; set; } = "";

        public bool IsSelecting => SelectionStartX != -1 && SelectionStartY != -1;

        public EditorCore()
        {
            Lines = new List<string> { "" };
            CursorX = 0;
            CursorY = 0;
            ScrollX = 0;
            ScrollY = 0;
        }

        public void StartSelection()
        {
            if (!IsSelecting)
            {
                SelectionStartX = CursorX;
                SelectionStartY = CursorY;
            }
        }

        public void ClearSelection()
        {
            SelectionStartX = -1;
            SelectionStartY = -1;
        }

        public (int startY, int startX, int endY, int endX) GetSelectionBounds()
        {
            if (!IsSelecting) return (-1, -1, -1, -1);
            bool startFirst = (SelectionStartY < CursorY) || (SelectionStartY == CursorY && SelectionStartX <= CursorX);
            if (startFirst) return (SelectionStartY, SelectionStartX, CursorY, CursorX);
            else return (CursorY, CursorX, SelectionStartY, SelectionStartX);
        }

        public string GetSelectedText()
        {
            var bounds = GetSelectionBounds();
            if (bounds.startY == -1 || (bounds.startY == bounds.endY && bounds.startX == bounds.endX)) return "";

            System.Text.StringBuilder sb = new System.Text.StringBuilder();
            for (int y = bounds.startY; y <= bounds.endY; y++)
            {
                string line = Lines[y];
                int start = (y == bounds.startY) ? bounds.startX : 0;
                int end = (y == bounds.endY) ? bounds.endX : line.Length;
                
                sb.Append(line.Substring(start, end - start));
                if (y < bounds.endY) sb.AppendLine();
            }
            return sb.ToString();
        }

        public void DeleteSelection()
        {
            if (!IsSelecting) return;
            var bounds = GetSelectionBounds();
            if (bounds.startY == -1 || (bounds.startY == bounds.endY && bounds.startX == bounds.endX)) 
            {
                ClearSelection();
                return;
            }

            string startLine = Lines[bounds.startY].Substring(0, bounds.startX);
            string endLine = Lines[bounds.endY].Substring(bounds.endX);
            Lines[bounds.startY] = startLine + endLine;

            for (int y = bounds.endY; y > bounds.startY; y--)
            {
                Lines.RemoveAt(y);
            }

            CursorY = bounds.startY;
            CursorX = bounds.startX;
            ClearSelection();
        }

        public void Copy()
        {
            string txt = GetSelectedText();
            if (!string.IsNullOrEmpty(txt)) ClipboardData = txt;
        }

        public void Cut()
        {
            if (!IsSelecting) return;
            SaveState?.Invoke();
            Copy();
            DeleteSelection();
            IsDirty = true;
        }

        public void Paste()
        {
            if (string.IsNullOrEmpty(ClipboardData)) return;

            SaveState?.Invoke();
            
            if (IsSelecting) DeleteSelection();
            IsDirty = true;
            
            string[] parts = ClipboardData.Replace("\r", "").Split('\n');
            if (parts.Length == 1)
            {
                Lines[CursorY] = Lines[CursorY].Insert(CursorX, parts[0]);
                CursorX += parts[0].Length;
            }
            else
            {
                string curLine = Lines[CursorY];
                string before = curLine.Substring(0, CursorX);
                string after = curLine.Substring(CursorX);
                
                Lines[CursorY] = before + parts[0];
                for (int i = 1; i < parts.Length - 1; i++)
                {
                    Lines.Insert(CursorY + i, parts[i]);
                }
                Lines.Insert(CursorY + parts.Length - 1, parts[parts.Length - 1] + after);
                
                CursorY += parts.Length - 1;
                CursorX = parts[parts.Length - 1].Length;
            }
        }

        public void InsertCharacter(char c)
        {
            if (IsSelecting) DeleteSelection();
            if (CursorY >= Lines.Count) return;

            string line = Lines[CursorY];
            if (CursorX > line.Length) CursorX = line.Length;
            
            Lines[CursorY] = line.Insert(CursorX, c.ToString());
            CursorX++;
        }

        public void InsertNewLine()
        {
            if (IsSelecting) DeleteSelection();
            if (CursorY >= Lines.Count) return;
            string line = Lines[CursorY];
            string before = line.Substring(0, CursorX);
            string after = line.Substring(CursorX);
            
            Lines[CursorY] = before;
            Lines.Insert(CursorY + 1, after);
            CursorY++;
            CursorX = 0;
        }

        public void Backspace()
        {
            if (IsSelecting) { DeleteSelection(); return; }
            if (CursorX > 0)
            {
                string line = Lines[CursorY];
                Lines[CursorY] = line.Remove(CursorX - 1, 1);
                CursorX--;
            }
            else if (CursorY > 0)
            {
                string currentLine = Lines[CursorY];
                CursorY--;
                string prevLine = Lines[CursorY];
                CursorX = prevLine.Length;
                Lines[CursorY] = prevLine + currentLine;
                Lines.RemoveAt(CursorY + 1);
            }
        }

        public void CtrlBackspace()
        {
            if (IsSelecting) { DeleteSelection(); return; }
            if (CursorX == 0 && CursorY > 0)
            {
                Backspace();
                return;
            }
            int r = CursorX;
            MoveCursorWordLeft();
            int l = CursorX;
            Lines[CursorY] = Lines[CursorY].Remove(l, r - l);
            CursorX = l;
        }

        public void Delete()
        {
            if (IsSelecting) { DeleteSelection(); return; }
            if (CursorY >= Lines.Count) return;
            string line = Lines[CursorY];
            if (CursorX < line.Length)
            {
                Lines[CursorY] = line.Remove(CursorX, 1);
            }
            else if (CursorY < Lines.Count - 1)
            {
                string nextLine = Lines[CursorY + 1];
                Lines[CursorY] = line + nextLine;
                Lines.RemoveAt(CursorY + 1);
            }
        }
        
        public void InsertTab()
        {
            InsertCharacter(' ');
            InsertCharacter(' ');
            InsertCharacter(' ');
            InsertCharacter(' ');
        }
        
        public void MoveCursorLeft()
        {
            if (CursorX > 0) CursorX--;
            else if (CursorY > 0)
            {
                CursorY--;
                CursorX = Lines[CursorY].Length;
            }
        }

        public void MoveCursorWordLeft()
        {
            if (CursorX == 0 && CursorY > 0)
            {
                MoveCursorLeft();
                return;
            }
            string line = Lines[CursorY];
            while (CursorX > 0 && line[CursorX - 1] == ' ') CursorX--;
            while (CursorX > 0 && line[CursorX - 1] != ' ') CursorX--;
        }

        public void MoveCursorRight()
        {
            if (CursorX < Lines[CursorY].Length) CursorX++;
            else if (CursorY < Lines.Count - 1)
            {
                CursorY++;
                CursorX = 0;
            }
        }

        public void MoveCursorWordRight()
        {
            if (CursorX >= Lines[CursorY].Length && CursorY < Lines.Count - 1)
            {
                MoveCursorRight();
                return;
            }
            string line = Lines[CursorY];
            while (CursorX < line.Length && line[CursorX] != ' ') CursorX++;
            if (CursorX < line.Length && line[CursorX] == ' ') CursorX++;
        }
        
        public void MoveCursorUp()
        {
            if (CursorY > 0)
            {
                CursorY--;
                if (CursorX > Lines[CursorY].Length) CursorX = Lines[CursorY].Length;
            }
        }

        public void MoveCursorDown()
        {
            if (CursorY < Lines.Count - 1)
            {
                CursorY++;
                if (CursorX > Lines[CursorY].Length) CursorX = Lines[CursorY].Length;
            }
        }
    }
}
