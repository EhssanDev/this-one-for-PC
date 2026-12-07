using System;
using System.IO;
using System.Text.Json;
using System.Windows.Media.Imaging;
using IdeaBoard.Models;

namespace IdeaBoard.Services
{
    /// Reads and writes the board's state to disk, and manages a private copy of every image
    /// used on the board so the board never breaks if the original file is moved or deleted.
    public static class BoardStore
    {
        public static readonly string RootFolder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "IdeaBoard");

        public static readonly string ImagesFolder = Path.Combine(RootFolder, "images");

        private static string StateFile => Path.Combine(RootFolder, "board.json");

        public static BoardState Load()
        {
            try
            {
                Directory.CreateDirectory(RootFolder);
                Directory.CreateDirectory(ImagesFolder);
                if (!File.Exists(StateFile)) return new BoardState();
                var json = File.ReadAllText(StateFile);
                return JsonSerializer.Deserialize<BoardState>(json) ?? new BoardState();
            }
            catch
            {
                return new BoardState();
            }
        }

        public static void Save(BoardState state)
        {
            try
            {
                Directory.CreateDirectory(RootFolder);
                var json = JsonSerializer.Serialize(state, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(StateFile, json);
            }
            catch
            {
                // best effort — a failed save should never crash the board
            }
        }

        /// Copies an external image file into the managed images folder and returns its stored file name.
        public static string ImportImageFile(string sourcePath)
        {
            Directory.CreateDirectory(ImagesFolder);
            var ext = Path.GetExtension(sourcePath);
            if (string.IsNullOrWhiteSpace(ext)) ext = ".png";
            var name = Guid.NewGuid().ToString("N") + ext;
            File.Copy(sourcePath, Path.Combine(ImagesFolder, name), true);
            return name;
        }

        /// Saves a clipboard-pasted bitmap as a PNG into the managed images folder.
        public static string ImportImageBitmap(BitmapSource bitmap)
        {
            Directory.CreateDirectory(ImagesFolder);
            var name = Guid.NewGuid().ToString("N") + ".png";
            var path = Path.Combine(ImagesFolder, name);
            var encoder = new PngBitmapEncoder();
            encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (var fs = new FileStream(path, FileMode.Create))
            {
                encoder.Save(fs);
            }
            return name;
        }

        public static string ImagePath(string fileName) => Path.Combine(ImagesFolder, fileName);
    }
}
