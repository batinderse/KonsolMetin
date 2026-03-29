using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace KonsolMetin
{
    public class FileManager
    {
        public string? CurrentFilePath { get; private set; }
        public Renderer? AppRenderer { get; set; }

        public FileManager()
        {
            CurrentFilePath = null;
        }

        public bool IsFileManagerOpen { get; set; } = false;

        public string? OpenFileDialog(string mode, EditorCore editor)
        {
            Console.SetCursorPosition(0, Console.WindowHeight - 1);
            Console.Write($"OpenFileDialog çağrıldı: {mode}, path={CurrentFilePath}");
            Console.ReadKey(true);
            
            if (mode == "save" && CurrentFilePath != null)
            {
                return CurrentFilePath;
            }
            
            return ShowFileManager(mode);
               private List<string> GetEntries(string directory)
        {
            var result = new List<string>();
            try
            {
                foreach (var d in Directory.GetDirectories(directory))
                    result.Add("[KLASÖR] " + Path.GetFileName(d));
                
                foreach (var f in Directory.GetFiles(directory))
                    result.Add("[DOSYA] " + Path.GetFileName(f));
            }
            catch { }
            return result;
        }

        public string? ShowFileManager(string mode)
        {
            IsFileManagerOpen = true;

            string currentPath = Directory.GetCurrentDirectory();
            int selectedIndex = 0;
            string fileNameInput = "";
            string errorMessage = "";

            List<string> entries = GetEntries(currentPath);

            while (true)
            {
                Console.Clear();
                Console.BackgroundColor = ConsoleColor.DarkRed;
                Console.ForegroundColor = ConsoleColor.White;
                
                string title = mode == "open" ? "Dosya Aç" : (mode == "save" ? "Dosya Kaydet" : "Dosya Farklı Kaydet");
                string header = $"=== {title} === [YÖN: Gezin, SAĞ/ENTER: Seç/Gir, SOL: Üst Dizin, ESC: İptal]";
                if (header.Length > Console.WindowWidth) header = header.Substring(0, Console.WindowWidth);
                Console.WriteLine(header.PadRight(Console.WindowWidth));
                Console.ResetColor();
                Console.WriteLine($"Dizin: {currentPath}\n");

                if (entries.Count == 0)
                {
                    Console.WriteLine("(Boş Dizin)");
                }

                int maxLines = Console.WindowHeight - 8;
                if (maxLines < 5) maxLines = 5;
                int startView = Math.Max(0, selectedIndex - maxLines / 2);
                startView = Math.Max(0, Math.Min(startView, Math.Max(0, entries.Count - maxLines)));
                int endView = Math.Min(entries.Count, startView + maxLines);

                for (int i = startView; i < endView; i++)
                {
                    if (i == selectedIndex)
                    {
                        Console.BackgroundColor = ConsoleColor.White;
                        Console.ForegroundColor = ConsoleColor.Black;
                    }

                    string displayName = entries[i];
                    if (displayName.Length > 30) displayName = displayName.Substring(0, 27) + "...";
                    if (displayName.Length >= Console.WindowWidth) displayName = displayName.Substring(0, Console.WindowWidth - 1);
                    
                    Console.WriteLine(displayName);
                    Console.ResetColor();
                }

                Console.SetCursorPosition(0, Console.WindowHeight - 3);
                Console.WriteLine(new string('-', Console.WindowWidth));
                Console.BackgroundColor = ConsoleColor.DarkRed;
                Console.Write("Dosya adı: " + fileNameInput);
                Console.ResetColor();

                if (!string.IsNullOrEmpty(errorMessage))
                {
                    Console.SetCursorPosition(0, Console.WindowHeight - 1);
                    Console.BackgroundColor = ConsoleColor.Red;
                    Console.ForegroundColor = ConsoleColor.White;
                    Console.Write(errorMessage.PadRight(Console.WindowWidth));
                    Console.ResetColor();
                }

                var key = Console.ReadKey(true);
                errorMessage = ""; 

                if (key.Key == ConsoleKey.Escape)
                {
                    IsFileManagerOpen = false;
                    AppRenderer?.Redraw();
                    return null;
                }
                else if (key.Key == ConsoleKey.UpArrow)
                {
                    if (entries.Count > 0)
                    {
                        selectedIndex = Math.Max(0, selectedIndex - 1);
                    }
                }
                else if (key.Key == ConsoleKey.DownArrow)
                {
                    if (entries.Count > 0)
                    {
                        selectedIndex = Math.Min(entries.Count - 1, selectedIndex + 1);
                    }
                }
                else if (key.Key == ConsoleKey.LeftArrow)
                {
                    DirectoryInfo? parent = Directory.GetParent(currentPath);
                    if (parent != null)
                    {
                        currentPath = parent.FullName;
                        selectedIndex = 0;
                        fileNameInput = "";
                        entries = GetEntries(currentPath);
                    }
                }
                else if (key.Key == ConsoleKey.RightArrow || key.Key == ConsoleKey.Enter)
                {
                    if (entries.Count > 0 && selectedIndex >= 0 && selectedIndex < entries.Count)
                    {
                        string selected = entries[selectedIndex];
                        bool isDir = selected.StartsWith("[KLASÖR]");
                        string name = selected.Replace("[KLASÖR] ", "").Replace("[DOSYA] ", "").Trim();
                        string fullPath = Path.Combine(currentPath, name);
                        
                        if (isDir && Directory.Exists(fullPath))
                        {
                            currentPath = fullPath;
                            selectedIndex = 0;
                            fileNameInput = "";
                            entries = GetEntries(currentPath);
                            continue;
                        }
                        else if (!isDir && File.Exists(fullPath))
                        {
                            if (key.Key == ConsoleKey.RightArrow)
                            {
                                fileNameInput = name;
                                continue;
                            }
                            else if (key.Key == ConsoleKey.Enter)
                            {
                                fileNameInput = name; // Enter ile de seçmiş oluruz ve işleme devam eder
                            }
                        }
                    }
                    
                    if (key.Key == ConsoleKey.Enter)
                    {
                        if (string.IsNullOrWhiteSpace(fileNameInput))
                        {
                            errorMessage = "Dosya adı boş olamaz!";
                            continue;
                        }

                        if (!Path.HasExtension(fileNameInput))
                        {
                            fileNameInput += ".txt";
                        }
                        
                        string finalPath = Path.Combine(currentPath, fileNameInput);

                        if (mode == "open")
                        {
                            if (!File.Exists(finalPath))
                            {
                                errorMessage = "Dosya bulunamadı!";
                                continue;
                            }
                        }
                        
                        IsFileManagerOpen = false;
                        AppRenderer?.Redraw();
                        return finalPath;
                    }
                }
                else if (key.Key == ConsoleKey.Backspace)
                {
                    if (fileNameInput.Length > 0)
                    {
                        fileNameInput = fileNameInput.Substring(0, fileNameInput.Length - 1);
                    }
                }
                else if (!char.IsControl(key.KeyChar))
                {
                    fileNameInput += key.KeyChar;
                }
            }
        }

        public void SaveFile(string path, string content)
        {
            try
            {
                File.WriteAllText(path, content, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Yazma hatası: " + ex.Message);    
            }
        }

        public string LoadFile(string path)
        {
            try
            {
                return File.ReadAllText(path, Encoding.UTF8);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Okuma hatası: " + ex.Message);
                return "";
            }
        }

        public void Open(EditorCore editor)
        {
            string? path = OpenFileDialog("open", editor);
            if (path == null) return;
            
            if (!File.Exists(path))
            {
                AppRenderer?.Prompt("Dosya bulunamadı! Devam etmek için Enter'a basın...");
                AppRenderer?.Redraw();
                return;
            }
            
            editor.Lines = new List<string>(File.ReadAllLines(path, Encoding.UTF8));
            if (editor.Lines.Count == 0) editor.Lines.Add("");
            
            CurrentFilePath = path;
            editor.CursorY = 0;
            editor.CursorX = 0;
            editor.ScrollY = 0;
            editor.ScrollX = 0;
            editor.IsDirty = false;
            editor.ClearSelection();
            
            AppRenderer?.Redraw();
        }

        public void Save(EditorCore editor)
        {
            string? path = OpenFileDialog("save", editor);
            if (path == null) return; // ESC ile iptal
            CurrentFilePath = path;
            
            try
            {
                File.WriteAllLines(CurrentFilePath, editor.Lines, Encoding.UTF8);
                editor.IsDirty = false;
                AppRenderer?.Redraw();
            }
            catch (Exception ex)
            {
                AppRenderer?.Prompt("Kaydetme hatası: " + ex.Message);
            }
        }

        public void SaveAs(EditorCore editor)
        {
            string? path = OpenFileDialog("saveas", editor);
            if (path == null) return;
            
            CurrentFilePath = path;
            try
            {
                File.WriteAllLines(CurrentFilePath, editor.Lines, Encoding.UTF8);
                editor.IsDirty = false;
                AppRenderer?.Redraw();
            }
            catch (Exception ex)
            {
                AppRenderer?.Prompt("Kaydetme hatası: " + ex.Message);
            }
        }
    }
}
