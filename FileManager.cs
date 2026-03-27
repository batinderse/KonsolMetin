using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace KonsolMetin
{
    public class FileManager
    {
        public string CurrentFilePath { get; private set; }
        public Renderer AppRenderer { get; set; }

        public FileManager()
        {
            CurrentFilePath = null;
        }

        public string OpenFileDialog(string mode)
        {
            string currentPath = Directory.GetCurrentDirectory();
            int selectedIndex = 0;
            string fileNameInput = "";
            string errorMessage = "";

            while (true)
            {
                Console.Clear();
                Console.BackgroundColor = ConsoleColor.DarkRed;
                Console.ForegroundColor = ConsoleColor.White;
                
                string title = mode == "open" ? "Dosya Aç" : (mode == "save" ? "Dosya Kaydet" : "Dosya Farklı Kaydet");
                string header = $"=== {title} === [YÖN: Gezin, SAĞ/ENTER: Klasöre Gir, SOL: Üst Dizin, ESC: İptal]";
                if (header.Length > Console.WindowWidth) header = header.Substring(0, Console.WindowWidth);
                Console.WriteLine(header.PadRight(Console.WindowWidth));
                Console.ResetColor();
                Console.WriteLine($"Dizin: {currentPath}\n");

                List<string> items = new List<string>();
                try
                {
                    items.AddRange(Directory.GetDirectories(currentPath));
                    items.AddRange(Directory.GetFiles(currentPath));
                }
                catch (UnauthorizedAccessException)
                {
                    if (string.IsNullOrEmpty(errorMessage)) errorMessage = "Erişim reddedildi.";
                }
                catch (Exception ex)
                {
                    if (string.IsNullOrEmpty(errorMessage)) errorMessage = $"Hata: {ex.Message}";
                }

                if (items.Count == 0)
                {
                    Console.WriteLine("(Boş Dizin)");
                }

                int maxLines = Console.WindowHeight - 8;
                if (maxLines < 5) maxLines = 5;
                int startView = Math.Max(0, selectedIndex - maxLines / 2);
                startView = Math.Max(0, Math.Min(startView, Math.Max(0, items.Count - maxLines)));
                int endView = Math.Min(items.Count, startView + maxLines);

                for (int i = startView; i < endView; i++)
                {
                    if (i == selectedIndex)
                    {
                        Console.BackgroundColor = ConsoleColor.White;
                        Console.ForegroundColor = ConsoleColor.Black;
                    }

                    string displayName = "";
                    bool isDir = Directory.Exists(items[i]);
                    string rawName = Path.GetFileName(items[i]);
                    
                    if (isDir) displayName = "[KLASÖR] " + rawName;
                    else displayName = rawName;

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
                    AppRenderer?.Redraw();
                    return null;
                }
                else if (key.Key == ConsoleKey.UpArrow)
                {
                    if (items.Count > 0)
                    {
                        selectedIndex = Math.Max(0, selectedIndex - 1);
                        var item = items[selectedIndex];
                        if (!Directory.Exists(item)) fileNameInput = Path.GetFileName(item);
                        else fileNameInput = "";
                    }
                }
                else if (key.Key == ConsoleKey.DownArrow)
                {
                    if (items.Count > 0)
                    {
                        selectedIndex = Math.Min(items.Count - 1, selectedIndex + 1);
                        var item = items[selectedIndex];
                        if (!Directory.Exists(item)) fileNameInput = Path.GetFileName(item);
                        else fileNameInput = "";
                    }
                }
                else if (key.Key == ConsoleKey.LeftArrow)
                {
                    var parent = Directory.GetParent(currentPath);
                    if (parent != null)
                    {
                        currentPath = parent.FullName;
                        selectedIndex = 0;
                        fileNameInput = "";
                    }
                }
                else if (key.Key == ConsoleKey.RightArrow)
                {
                    if (items.Count > 0 && selectedIndex >= 0 && selectedIndex < items.Count)
                    {
                        string selected = items[selectedIndex];
                        if (Directory.Exists(selected))
                        {
                            currentPath = selected;
                            selectedIndex = 0;
                            fileNameInput = "";
                        }
                    }
                }
                else if (key.Key == ConsoleKey.Enter)
                {
                    if (items.Count > 0 && selectedIndex >= 0 && selectedIndex < items.Count && Directory.Exists(items[selectedIndex]) && string.IsNullOrEmpty(fileNameInput))
                    {
                        currentPath = items[selectedIndex];
                        selectedIndex = 0;
                        fileNameInput = "";
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(fileNameInput))
                    {
                        errorMessage = "Dosya adı boş olamaz!";
                        continue;
                    }

                    string fullPath = Path.Combine(currentPath, fileNameInput);

                    if (!Path.HasExtension(fullPath))
                    {
                        fullPath += ".txt";
                    }

                    if (mode == "open")
                    {
                        if (!File.Exists(fullPath))
                        {
                            errorMessage = "Dosya bulunamadı!";
                            continue;
                        }
                    }
                    
                    AppRenderer?.Redraw();
                    return fullPath;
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
            string path = OpenFileDialog("open");
            if (!string.IsNullOrEmpty(path))
            {
                CurrentFilePath = path;
                string content = LoadFile(path);
                
                string[] array = content.Replace("\r", "").Split('\n');
                editor.Lines.Clear();
                if (array.Length == 0) editor.Lines.Add("");
                else editor.Lines.AddRange(array);
                
                editor.CursorX = 0;
                editor.CursorY = 0;
                editor.ScrollX = 0;
                editor.ScrollY = 0;
                editor.IsDirty = false;
                editor.ClearSelection();
            }
            AppRenderer?.Redraw();
        }

        public void Save(EditorCore editor)
        {
            if (string.IsNullOrEmpty(CurrentFilePath))
            {
                SaveAs(editor);
            }
            else
            {
                string content = string.Join("\n", editor.Lines);
                SaveFile(CurrentFilePath, content);
                editor.IsDirty = false;
                AppRenderer?.Redraw();
            }
        }

        public void SaveAs(EditorCore editor)
        {
            string path = OpenFileDialog("saveas");
            if (!string.IsNullOrEmpty(path))
            {
                CurrentFilePath = path;
                string content = string.Join("\n", editor.Lines);
                SaveFile(CurrentFilePath, content);
                editor.IsDirty = false;
            }
            AppRenderer?.Redraw();
        }
    }
}
