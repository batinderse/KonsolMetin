using System;

namespace KonsolMetin
{
    public class InputHandler
    {
        private EditorCore _editor;
        private FileManager _fileManager;
        private Renderer _renderer;
        private UndoStack _undoStack;
        private SearchEngine _searchEngine;

        public InputHandler(EditorCore editor, Renderer renderer, FileManager fileManager, UndoStack undoStack, SearchEngine searchEngine)
        {
            _editor = editor;
            _renderer = renderer;
            _fileManager = fileManager;
            _undoStack = undoStack;
            _searchEngine = searchEngine;
            _editor.SaveState = _undoStack.Snapshot;
        }

        public bool HandleInput()
        {
            if (!Console.KeyAvailable) return true;

            var keyInfo = Console.ReadKey(true);
            
            if (keyInfo.Key == ConsoleKey.Escape)
            {
                // Katman 1 — Dosya yöneticisi:
                // (Dosya yöneticisi senkron çalıştığı için ESC'yi kendi "while" döngüsünde yutup "null" döndürüyor, buraya hiç düşmez)

                // Katman 2 — Arama modu:
                if (!string.IsNullOrEmpty(_searchEngine.LastQuery) || _searchEngine.Matches.Count > 0)
                {
                    _searchEngine.Search(""); // ClearHighlights işlevi görür
                    _renderer.RenderAll();
                    return true;
                }

                // Katman 3 — Değiştirme modu:
                // (CTRL+H, kendi Prompt döngüsünde ESC ile iptal olup buraya gelmeden kapanıyor)

                // Katman 4 — Gezinme modu:
                // (CTRL+G, HandleSearchNavigation kendi döngüsünde ESC ile bitiyor)

                // Katman 5 — Hiçbir mod yoksa çıkış:
                if (_editor.IsDirty)
                {
                    // Ekranın altında sor:
                    int row = Console.WindowHeight - 1;
                    Console.SetCursorPosition(0, row);
                    Console.BackgroundColor = ConsoleColor.Red;
                    Console.ForegroundColor = ConsoleColor.White;
                    string askMsg = "Kaydetmek istiyor musunuz? (y/n): ";
                    Console.Write(askMsg.PadRight(Console.WindowWidth).Substring(0, Console.WindowWidth));
                    Console.SetCursorPosition(askMsg.Length, row);
                    Console.ResetColor();

                    var k = Console.ReadKey(true);
                    
                    if (k.KeyChar == 'y' || k.KeyChar == 'Y')
                    {
                        _fileManager.Save(_editor);
                        Environment.Exit(0);
                    }
                    else if (k.KeyChar == 'n' || k.KeyChar == 'N')
                    {
                        Environment.Exit(0);
                    }
                    else
                    {
                        // Başka tuş → iptal, editöre dön
                        _renderer.RenderAll();
                        return true;
                    }
                }
                else
                {
                    Environment.Exit(0);
                }
                return false;
            }
            
            bool isMutation = false;
            if (keyInfo.Modifiers.HasFlag(ConsoleModifiers.Control) && 
                (keyInfo.Key == ConsoleKey.Backspace))
                isMutation = true;
            else if (!keyInfo.Modifiers.HasFlag(ConsoleModifiers.Control) && 
                (keyInfo.Key == ConsoleKey.Backspace || keyInfo.Key == ConsoleKey.Delete || 
                 keyInfo.Key == ConsoleKey.Enter || keyInfo.Key == ConsoleKey.Tab || !char.IsControl(keyInfo.KeyChar)))
                isMutation = true;
                
            if (isMutation)
            {
                _undoStack.Snapshot();
                _editor.IsDirty = true;
            }
            
            if (keyInfo.Modifiers.HasFlag(ConsoleModifiers.Control))
            {
                if (keyInfo.Key == ConsoleKey.O) _fileManager.Open(_editor);
                else if (keyInfo.Modifiers.HasFlag(ConsoleModifiers.Control) && keyInfo.Modifiers.HasFlag(ConsoleModifiers.Shift) && keyInfo.Key == ConsoleKey.S)
                {
                    Console.SetCursorPosition(0, Console.WindowHeight - 1);
                    Console.Write("CTRL+SHIFT+S ALINDI - DEVAM ICIN TUSA BASIN");
                    Console.ReadKey(true);
                    _fileManager.SaveAs(_editor);
                }
                else if (keyInfo.Modifiers.HasFlag(ConsoleModifiers.Control) && !keyInfo.Modifiers.HasFlag(ConsoleModifiers.Shift) && keyInfo.Key == ConsoleKey.S)
                {
                    _fileManager.Save(_editor);
                }
                else if (keyInfo.Key == ConsoleKey.Z) _undoStack.Undo();
                else if (keyInfo.Key == ConsoleKey.C) _editor.Copy();
                else if (keyInfo.Key == ConsoleKey.X) _editor.Cut();
                else if (keyInfo.Key == ConsoleKey.V) _editor.Paste();
                else if (keyInfo.Key == ConsoleKey.F)
                {
                    string q = _renderer.Prompt("Bul (Aranacak Kelime):");
                    if (!string.IsNullOrEmpty(q))
                    {
                        if (!_searchEngine.Search(q))
                        {
                            _renderer.Prompt("Bulunamadı. Devam etmek için bir tuşa basın...");
                        }
                    }
                }
                else if (keyInfo.Key == ConsoleKey.G)
                {
                    _searchEngine.HandleSearchNavigation();
                }
                else if (keyInfo.Key == ConsoleKey.H)
                {
                    string q = _renderer.Prompt("Değiştirilecek Metin:");
                    if (!string.IsNullOrEmpty(q))
                    {
                        string r = _renderer.Prompt("Yeni Metin:");
                        if (r != null)
                        {
                            _undoStack.Snapshot();
                            int count = _searchEngine.ReplaceAll(q, r);
                            _renderer.Prompt($"{count} eşleşme değiştirildi. Devam etmek için bir tuşa basın...");
                        }
                    }
                }
                else if (keyInfo.Key == ConsoleKey.Backspace) _editor.CtrlBackspace();
                else if (keyInfo.Key == ConsoleKey.LeftArrow || keyInfo.Key == ConsoleKey.RightArrow || 
                         keyInfo.Key == ConsoleKey.UpArrow || keyInfo.Key == ConsoleKey.DownArrow)
                {
                    bool isShift = keyInfo.Modifiers.HasFlag(ConsoleModifiers.Shift);
                    _editor.StartSelection();
                    
                    if (isShift)
                    {
                        if (keyInfo.Key == ConsoleKey.LeftArrow) _editor.MoveCursorWordLeft();
                        else if (keyInfo.Key == ConsoleKey.RightArrow) _editor.MoveCursorWordRight();
                        else if (keyInfo.Key == ConsoleKey.UpArrow) _editor.MoveCursorUp();
                        else if (keyInfo.Key == ConsoleKey.DownArrow) _editor.MoveCursorDown();
                    }
                    else
                    {
                        if (keyInfo.Key == ConsoleKey.LeftArrow) _editor.MoveCursorLeft();
                        else if (keyInfo.Key == ConsoleKey.RightArrow) _editor.MoveCursorRight();
                        else if (keyInfo.Key == ConsoleKey.UpArrow) _editor.MoveCursorUp();
                        else if (keyInfo.Key == ConsoleKey.DownArrow) _editor.MoveCursorDown();
                    }
                }
            }
            else
            {
                if (keyInfo.Key == ConsoleKey.LeftArrow || keyInfo.Key == ConsoleKey.RightArrow || 
                    keyInfo.Key == ConsoleKey.UpArrow || keyInfo.Key == ConsoleKey.DownArrow)
                {
                    _editor.ClearSelection();
                    if (keyInfo.Key == ConsoleKey.LeftArrow) _editor.MoveCursorLeft();
                    else if (keyInfo.Key == ConsoleKey.RightArrow) _editor.MoveCursorRight();
                    else if (keyInfo.Key == ConsoleKey.UpArrow) _editor.MoveCursorUp();
                    else if (keyInfo.Key == ConsoleKey.DownArrow) _editor.MoveCursorDown();
                }
                else if (keyInfo.Key == ConsoleKey.Backspace) _editor.Backspace();
                else if (keyInfo.Key == ConsoleKey.Delete) _editor.Delete();
                else if (keyInfo.Key == ConsoleKey.Enter) _editor.InsertNewLine();
                else if (keyInfo.Key == ConsoleKey.Tab) _editor.InsertTab();
                else if (!char.IsControl(keyInfo.KeyChar))
                {
                    _editor.InsertCharacter(keyInfo.KeyChar);
                }
            }

            _renderer.RenderAll();
            _renderer.ForceCursorVisible();

            return true;
        }
    }
}
