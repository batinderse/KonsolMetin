using System;
using System.Text;
using System.Threading;

namespace KonsolMetin
{
    class Program
    {
        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            Console.InputEncoding = Encoding.UTF8;
            System.Globalization.CultureInfo.CurrentCulture = new System.Globalization.CultureInfo("tr-TR");
            Console.TreatControlCAsInput = true;
            Console.CursorVisible = false;

            if (Console.WindowHeight < 30)
                Console.WindowHeight = 30;
            if (Console.WindowWidth < 80)
                Console.WindowWidth = 80;

            if (OperatingSystem.IsWindows())
            {
                Console.BufferHeight = Console.WindowHeight;
                Console.BufferWidth = Console.WindowWidth;
            }

            Console.Clear();

            FileManager fileManager = new FileManager();
            EditorCore editor = new EditorCore();
            UndoStack undoStack = new UndoStack(editor);
            Renderer renderer = new Renderer(editor, fileManager);
            fileManager.AppRenderer = renderer;
            
            SearchEngine searchEngine = new SearchEngine(editor, renderer);
            renderer.SearchEngine = searchEngine;
            InputHandler inputHandler = new InputHandler(editor, renderer, fileManager, undoStack, searchEngine);

            renderer.RenderAll();

            bool isRunning = true;
            while (isRunning)
            {
                isRunning = inputHandler.HandleInput();
                Thread.Sleep(10); 
            }

            renderer.Stop();
            Console.Clear();
            Console.WriteLine("Cikis yapildi. Mini Notepad++");
        }
    }
}
