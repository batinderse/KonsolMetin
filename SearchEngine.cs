using System;
using System.Collections.Generic;

namespace KonsolMetin
{
    public class SearchEngine
    {
        private EditorCore _editor;
        private Renderer _renderer;
        
        public string LastQuery { get; private set; } = "";
        public List<(int y, int x)> Matches { get; private set; } = new List<(int y, int x)>();
        public int CurrentMatchIndex { get; private set; } = -1;

        public SearchEngine(EditorCore editor, Renderer renderer)
        {
            _editor = editor;
            _renderer = renderer;
        }

        private int[] BuildFailure(string pattern)
        {
            int[] f = new int[pattern.Length];
            int k = 0;
            for (int i = 1; i < pattern.Length; i++)
            {
                while (k > 0 && pattern[k] != pattern[i])
                    k = f[k - 1];
                if (pattern[k] == pattern[i]) k++;
                f[i] = k;
            }
            return f;
        }

        public bool Search(string query)
        {
            LastQuery = query;
            Matches.Clear();
            CurrentMatchIndex = -1;

            if (string.IsNullOrEmpty(query)) return false;

            string lowerPattern = query.ToLowerInvariant();
            int[] f = BuildFailure(lowerPattern);

            for (int i = 0; i < _editor.Lines.Count; i++)
            {
                string line = _editor.Lines[i].ToLowerInvariant();
                int k = 0;
                for (int j = 0; j < line.Length; j++)
                {
                    while (k > 0 && lowerPattern[k] != line[j])
                        k = f[k - 1];
                    if (lowerPattern[k] == line[j]) k++;
                    if (k == lowerPattern.Length)
                    {
                        Matches.Add((i, j - lowerPattern.Length + 1));
                        k = f[k - 1];
                    }
                }
            }
            if (Matches.Count > 0)
            {
                CurrentMatchIndex = 0;
                GoToMatch(CurrentMatchIndex);
                return true;
            }
            return false;
        }

        public void NextMatch()
        {
            if (Matches.Count == 0) return;
            CurrentMatchIndex = (CurrentMatchIndex + 1) % Matches.Count;
            GoToMatch(CurrentMatchIndex);
        }

        public void PrevMatch()
        {
            if (Matches.Count == 0) return;
            CurrentMatchIndex = (CurrentMatchIndex - 1 + Matches.Count) % Matches.Count;
            GoToMatch(CurrentMatchIndex);
        }

        private void GoToMatch(int index)
        {
            var match = Matches[index];
            _editor.CursorY = match.y;
            _editor.CursorX = match.x;
            _editor.ClearSelection();
        }

        public int ReplaceAll(string query, string replacement)
        {
            if (string.IsNullOrEmpty(query)) return 0;
            int count = 0;
            for (int i = 0; i < _editor.Lines.Count; i++)
            {
                string line = _editor.Lines[i];
                int index = 0;
                while ((index = line.IndexOf(query, index, StringComparison.OrdinalIgnoreCase)) != -1)
                {
                    line = line.Remove(index, query.Length).Insert(index, replacement);
                    index += replacement.Length;
                    count++;
                }
                _editor.Lines[i] = line;
            }
            Search(""); 
            return count;
        }

        public void HandleSearchNavigation()
        {
            if (Matches.Count == 0) return;
            
            while(true)
            {
                _renderer.RenderAll();
                Console.SetCursorPosition(0, Console.WindowHeight - 1);
                Console.BackgroundColor = ConsoleColor.DarkCyan;
                Console.ForegroundColor = ConsoleColor.White;
                string msg = $" Arama: {CurrentMatchIndex + 1}/{Matches.Count} [Sol/Sağ Ok: Gezin, ESC/Enter: Çıkış] ";
                Console.Write(msg.PadRight(Console.WindowWidth));
                Console.ResetColor();

                var k = Console.ReadKey(true);
                if (k.Key == ConsoleKey.Escape || k.Key == ConsoleKey.Enter) break;
                else if (k.Key == ConsoleKey.RightArrow) NextMatch();
                else if (k.Key == ConsoleKey.LeftArrow) PrevMatch();
            }
        }
    }
}
