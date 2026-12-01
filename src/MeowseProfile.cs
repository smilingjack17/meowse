using System;
using System.IO;
using System.Text;

namespace Meowse
{
    internal sealed class AppProfile
    {
        private readonly string directory;
        private readonly string previousPhoto;

        internal AppProfile(string directory, string previousPhoto)
        {
            this.directory = directory;
            this.previousPhoto = previousPhoto;
        }

        internal static AppProfile ForCurrentUser()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            return new AppProfile(Path.Combine(local, "meowse-v6"), null);
        }

        internal UiLanguage LoadLanguage()
        {
            try { return UiLanguage.FromCode(File.ReadAllText(Path.Combine(directory, "language.txt"))); }
            catch (IOException) { return UiLanguage.FromCode(null); }
            catch (UnauthorizedAccessException) { return UiLanguage.FromCode(null); }
        }

        internal void SaveLanguage(UiLanguage language)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(language.Code);
            WriteFile(Path.Combine(directory, "language.txt"), stream => stream.Write(bytes, 0, bytes.Length));
        }

        internal string ResolvePhoto()
        {
            string photo = Path.Combine(directory, "cat.png");
            if (File.Exists(photo) || !File.Exists(previousPhoto)) return photo;

            try
            {
                Directory.CreateDirectory(directory);
                File.Move(previousPhoto, photo);
                return photo;
            }
            catch (IOException) { return File.Exists(photo) ? photo : previousPhoto; }
            catch (UnauthorizedAccessException) { return File.Exists(photo) ? photo : previousPhoto; }
        }

        internal static void WriteFile(string path, Action<Stream> write)
        {
            string folder = Path.GetDirectoryName(path);
            Directory.CreateDirectory(folder);
            string temporary = Path.Combine(folder, Guid.NewGuid().ToString("N") + ".tmp");
            try
            {
                using (var stream = new FileStream(temporary, FileMode.CreateNew)) write(stream);
                if (File.Exists(path)) File.Replace(temporary, path, null);
                else
                {
                    try { File.Move(temporary, path); }
                    catch (IOException)
                    {
                        if (!File.Exists(path)) throw;
                        File.Replace(temporary, path, null);
                    }
                }
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }
        }
    }
}
