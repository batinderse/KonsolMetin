using System;
using System.Threading;

namespace KonsolMetin
{
    public class Renderer
    {
        private EditorCore _editor;
        private FileManager _fileManager;
        public SearchEngine? SearchEngine { get; set; } = null;
        private Timer _cursorTimer;
        private bool _cursorVisible = true;
        private object _renderLock = new object();
        private bool _isShuttingDown = false;
        
        public int ViewWidth { get; private set; }
        public int ViewHeight { get; private set; }
        private const int LineNumberWidth = 5;

        public Renderer(EditorCore editor, FileManager fileManager)
        {
            _editor = editor;
            _fileManager = fileManager;
            UpdateConsoleSize();
            _cursorTimer = new Timer(CursorBlinkCallback, null, 500, 500);
        }

        public void UpdateConsoleSize()
        {
            ViewWidth = Console.WindowWidth;
            ViewHeight = Console.WindowHeight - (_toolboxRowCount + 1);
        }

        public void RenderAll()
        {
            lock (_renderLock)
            {
                if (_isShuttingDown) return;
                
                Console.CursorVisible = false;
                RenderToolbar();
                RenderTextContent();
                RenderStatusBar();
                DrawSimulatedCursor();
            }
        }

        private int _toolboxRowCount = 1;

        private void RenderToolbar()
        {
            Console.SetCursorPosition(0, 0);
            Console.BackgroundColor = ConsoleColor.DarkGray;
            Console.ForegroundColor = ConsoleColor.White;

            string borderTop = "╔" + new string('═', Math.Max(0, Console.WindowWidth - 2)) + "╗";
            Console.Write(borderTop);

            if (Console.WindowHeight > 1)
            {
                Console.SetCursorPosition(0, 1);
                Console.Write("║ Dosya İşlemleri:".PadRight(Math.Max(0, Console.WindowWidth - 1)) + "║");
            }

            var items = new System.Collections.Generic.List<string>
            {
                "[Aç (CTRL+O)]",
                "[Kaydet (CTRL+A)]",
                "[Farklı Kaydet (CTRL+ALT+S)]",
                "[Ara (CTRL+F)]",
                "[Git (CTRL+G)]",
                "[Kopyala (CTRL+C)]",
                "[Yapıştır (CTRL+B)]",
                "[Değiştir (CTRL+H)]",
                "[Çıkış (ESC)]"
            };

            int x = 2, y = 2;
            Console.SetCursorPosition(0, y);
            Console.Write("║ ");
            
            foreach (var item in items)
            {
                if (x + item.Length + 1 > Console.WindowWidth - 1)
                {
                    Console.SetCursorPosition(x, y);
                    Console.Write(new string(' ', Console.WindowWidth - 1 - x) + "║");
                    x = 2;
                    y++;
                    Console.SetCursorPosition(0, y);
                    Console.Write("║ ");
                }
                Console.SetCursorPosition(x, y);
                Console.Write(item + " ");
                x += item.Length + 1;
            }
            if (x < Console.WindowWidth - 1)
            {
                Console.SetCursorPosition(x, y);
                Console.Write(new string(' ', Console.WindowWidth - 1 - x) + "║");
            }

            y++;
            Console.SetCursorPosition(0, y);
            string borderBottom = "╚" + new string('═', Console.WindowWidth - 2) + "╝";
            Console.Write(borderBottom);

            _toolboxRowCount = y + 1;
            Console.ResetColor();
        }

        private void RenderStatusBar()
        {
            int top = Console.WindowHeight - 1;
            if (top < 0) return;
            
            string name = _fileManager.CurrentFilePath == null ? "Yeni Dosya" : System.IO.Path.GetFileName(_fileManager.CurrentFilePath);
            string titleModified = _editor.IsDirty ? " *" : "";
            Console.Title = $"Mini Notepad++ — {name}{titleModified}";

            Console.SetCursorPosition(0, top);
            Console.BackgroundColor = ConsoleColor.DarkCyan;
            Console.ForegroundColor = ConsoleColor.White;
            string fileName = _fileManager.CurrentFilePath != null ? System.IO.Path.GetFileName(_fileManager.CurrentFilePath) : "Yeni Dosya";
            string status = $" Dosya: {fileName} | Satır: {_editor.CursorY + 1} | Sütun: {_editor.CursorX + 1} | Uzunluk: {_editor.Lines.Count} ";
            
            if (Console.WindowWidth > 0)
            {
                status = status.PadRight(Console.WindowWidth);
                if (status.Length > Console.WindowWidth)
                    status = status.Substring(0, Console.WindowWidth);
                Console.Write(status);
            }
            Console.ResetColor();
        }

        private void RenderTextContent()
        {
            if (_editor.CursorY < _editor.ScrollY) _editor.ScrollY = _editor.CursorY;
            if (_editor.CursorY >= _editor.ScrollY + ViewHeight) _editor.ScrollY = _editor.CursorY - ViewHeight + 1;
            
            if (_editor.CursorX < _editor.ScrollX) _editor.ScrollX = _editor.CursorX;
            int maxTextWidth = ViewWidth - LineNumberWidth;
            if (_editor.CursorX >= _editor.ScrollX + maxTextWidth) _editor.ScrollX = _editor.CursorX - maxTextWidth + 1;

            var bounds = _editor.GetSelectionBounds();
            bool isSelecting = bounds.startY != -1;

            for (int i = 0; i < ViewHeight; i++)
            {
                int absoluteY = _editor.ScrollY + i;
                int targetRow = i + _toolboxRowCount;

                if (targetRow < 0 || targetRow >= Console.WindowHeight - 1)
                    continue;

                Console.SetCursorPosition(0, targetRow); 

                if (absoluteY < _editor.Lines.Count)
                {
                    Console.BackgroundColor = ConsoleColor.DarkGray;
                    Console.ForegroundColor = ConsoleColor.White;
                    string lineStr = (absoluteY + 1).ToString();
                    if (lineStr.Length > LineNumberWidth - 1) lineStr = lineStr.Substring(0, LineNumberWidth - 1);
                    Console.Write(lineStr.PadLeft(LineNumberWidth - 1) + "|");
                    
                    Console.ResetColor();
                    string lineText = _editor.Lines[absoluteY];
                    if (_editor.ScrollX < lineText.Length)
                    {
                        string visibleText = lineText.Substring(_editor.ScrollX);
                        if (visibleText.Length > maxTextWidth)
                            visibleText = visibleText.Substring(0, maxTextWidth);
                        
                        for (int fx = 0; fx < visibleText.Length; fx++)
                        {
                            int absoluteX = _editor.ScrollX + fx;
                            bool inSelection = false;
                            bool isSearchMatch = false;
                            bool isActiveSearchMatch = false;

                            if (isSelecting)
                            {
                                if (absoluteY > bounds.startY && absoluteY < bounds.endY) inSelection = true;
                                else if (absoluteY == bounds.startY && absoluteY == bounds.endY)
                                {
                                    if (absoluteX >= bounds.startX && absoluteX < bounds.endX) inSelection = true;
                                }
                                else if (absoluteY == bounds.startY && absoluteX >= bounds.startX) inSelection = true;
                                else if (absoluteY == bounds.endY && absoluteX < bounds.endX) inSelection = true;
                            }
                            
                            if (SearchEngine != null && SearchEngine.Matches.Count > 0)
                            {
                                for (int mi = 0; mi < SearchEngine.Matches.Count; mi++)
                                {
                                    var match = SearchEngine.Matches[mi];
                                    if (match.y == absoluteY && absoluteX >= match.x && absoluteX < match.x + SearchEngine.LastQuery.Length)
                                    {
                                        isSearchMatch = true;
                                        if (mi == SearchEngine.CurrentMatchIndex)
                                        {
                                            isActiveSearchMatch = true;
                                        }
                                        break;
                                    }
                                }
                            }
                            
                            if (inSelection)
                            {
                                Console.BackgroundColor = ConsoleColor.Yellow;
                                Console.ForegroundColor = ConsoleColor.Black;
                            }
                            else if (isActiveSearchMatch)
                            {
                                Console.BackgroundColor = ConsoleColor.White;
                                Console.ForegroundColor = ConsoleColor.Black;
                            }
                            else if (isSearchMatch)
                            {
                                Console.BackgroundColor = ConsoleColor.Blue;
                                Console.ForegroundColor = ConsoleColor.White;
                            }
                            else
                            {
                                Console.ResetColor();
                            }
                            Console.Write(visibleText[fx]);
                        }
                        
                        Console.ResetColor();
                        if (visibleText.Length < maxTextWidth)
                            Console.Write(new string(' ', maxTextWidth - visibleText.Length));
                    }
                    else
                    {
                        Console.Write(new string(' ', maxTextWidth));
                    }
                }
                else
                {
                    Console.BackgroundColor = ConsoleColor.DarkGray;
                    Console.ForegroundColor = ConsoleColor.Magenta;
                    Console.Write("~".PadLeft(LineNumberWidth - 1) + "|");
                    Console.ResetColor();
                    Console.Write(new string(' ', maxTextWidth));
                }
            }
        }

        private void DrawSimulatedCursor()
        {
            if (_isShuttingDown) return;
            
            int screenX = LineNumberWidth + (_editor.CursorX - _editor.ScrollX);
            int screenY = _toolboxRowCount + (_editor.CursorY - _editor.ScrollY);
            
            if (screenX >= LineNumberWidth && screenX < Console.WindowWidth &&
                screenY >= _toolboxRowCount && screenY < Console.WindowHeight - 1)
            {
                Console.SetCursorPosition(screenX, screenY);
                if (_cursorVisible)
                {
                    char c = ' ';
                    if (_editor.CursorY < _editor.Lines.Count && _editor.CursorX < _editor.Lines[_editor.CursorY].Length)
                        c = _editor.Lines[_editor.CursorY][_editor.CursorX];
                    
                    Console.BackgroundColor = ConsoleColor.Black;
                    Console.ForegroundColor = ConsoleColor.White;
                    Console.Write("│");
                    Console.ResetColor();
                }
                else
                {
                    char c = ' ';
                    if (_editor.CursorY < _editor.Lines.Count && _editor.CursorX < _editor.Lines[_editor.CursorY].Length)
                        c = _editor.Lines[_editor.CursorY][_editor.CursorX];
                        
                    Console.ResetColor();
                    Console.Write(c);
                }
            }
            if (Console.WindowHeight > 0)
                Console.SetCursorPosition(0, Console.WindowHeight - 1); 
        }

        private void CursorBlinkCallback(object? state)
        {
            lock (_renderLock)
            {
                if (_isShuttingDown) return;
                if (_fileManager != null && _fileManager.IsFileManagerOpen) return;
                
                _cursorVisible = !_cursorVisible;
                DrawSimulatedCursor();
            }
        }

        public void ForceCursorVisible()
        {
            _cursorVisible = true;
            DrawSimulatedCursor(); 
        }

        public void Stop()
        {
            _isShuttingDown = true;
            _cursorTimer?.Dispose();
        }

        public void Redraw()
        {
            RenderAll();
        }
        public string Prompt(string msg)
        {
            return PromptBase(msg, ConsoleColor.DarkCyan, ConsoleColor.White);
        }

        public string PromptWithWarning(string msg)
        {
            return PromptBase(msg, ConsoleColor.Red,ConsoleColor.White);
        }
        public string PromptWithInput(string msg)
        {
            return PromptBase(msg, ConsoleColor.Yellow,ConsoleColor.Black);
        }
        public string PromptBase(string msg, ConsoleColor bgColor, ConsoleColor ftColor)
        {
            string userInput = "";
            while (true)
            {
                lock (_renderLock)
                {
                    int top = Console.WindowHeight - 1;
                    if (top >= 0)
                    {
                        Console.SetCursorPosition(0, top);
                        Console.BackgroundColor = bgColor;
                        Console.ForegroundColor = ftColor;
                        string display = msg + " " + userInput;
                        if (Console.WindowWidth > 0)
                        {
                            Console.Write(display.PadRight(Console.WindowWidth).Substring(0, Console.WindowWidth));
                            int cursorX = msg.Length + 1 + userInput.Length;
                            if (cursorX < Console.WindowWidth)
                                Console.SetCursorPosition(cursorX, top);
                        }
                        Console.CursorVisible = true;
                    }
                }

                
                var key = Console.ReadKey(true);
                
                if (key.Key == ConsoleKey.Enter)
                {
                    break;
                }
                else if (key.Key == ConsoleKey.Escape)
                {
                    userInput = null;
                    break;
                }
                else if (key.Key == ConsoleKey.Backspace)
                {
                    if (userInput.Length > 0)
                    {
                        userInput = userInput.Substring(0, userInput.Length - 1);
                    }
                }
                else if (!char.IsControl(key.KeyChar))
                {
                    userInput += key.KeyChar;
                }
            }
            
            lock (_renderLock)
            {
                Console.CursorVisible = false;
            }
            return userInput;
        }
    }
}
